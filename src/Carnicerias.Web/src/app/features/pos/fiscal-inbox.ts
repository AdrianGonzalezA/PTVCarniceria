import { Component, DestroyRef, ElementRef, HostListener, effect, inject, input, signal, untracked, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { firstValueFrom, timer } from 'rxjs';
import { FiscalInboxClient, FiscalInboxPage, FiscalTask } from '../../core/sales/fiscal-inbox-client';
import { FiscalDocumentClient } from '../../core/sales/fiscal-document-client';
import { ReceiptPdfClient } from '../../core/sales/receipt-pdf-client';

@Component({
  selector:'app-fiscal-inbox',
  templateUrl:'./fiscal-inbox.html',
  styleUrl:'./fiscal-inbox.scss',
})
export class FiscalInbox {
  readonly refreshToken = input('');
  private readonly client = inject(FiscalInboxClient);
  private readonly fiscal = inject(FiscalDocumentClient);
  private readonly receipts = inject(ReceiptPdfClient);
  private readonly destroy = inject(DestroyRef);
  private readonly bell = viewChild<ElementRef<HTMLButtonElement>>('bell');
  private revision = 0;
  private openingRevision = 0;
  protected readonly opened = signal(false);
  protected readonly resolved = signal(false);
  protected readonly page = signal(1);
  protected readonly data = signal<FiscalInboxPage | null>(null);
  protected readonly loading = signal(false);
  protected readonly listError = signal<string | null>(null);
  protected readonly actionError = signal<string | null>(null);
  protected readonly message = signal<string | null>(null);
  protected readonly busyId = signal<string | null>(null);

  constructor() {
    effect(() => { this.refreshToken(); untracked(() => this.load(true)); });
    timer(30000,30000).pipe(takeUntilDestroyed(this.destroy)).subscribe(() => {
      if (!this.loading() && !this.busyId()) this.load(true);
    });
  }
  protected toggle(): void {
    if (this.opened()) { this.close(); return; }
    this.openingRevision++;this.opened.set(true);this.load();
  }
  protected close(): void {
    this.openingRevision++;this.opened.set(false);
    this.bell()?.nativeElement.focus();
  }
  @HostListener('document:keydown.escape')
  protected escape(): void { if (this.opened()) this.close(); }
  protected switchView(resolved: boolean): void {
    this.resolved.set(resolved);this.page.set(1);this.load();
  }
  protected changePage(delta: number): void {
    this.page.update(value => value + delta);this.load();
  }
  protected load(quiet = false): void {
    const revision = ++this.revision;
    this.loading.set(true);
    if (!quiet) this.listError.set(null);
    this.client.list(this.resolved(),this.page()).pipe(takeUntilDestroyed(this.destroy)).subscribe({
      next:data => {
        if (revision !== this.revision) return;
        this.data.set(data);this.loading.set(false);this.listError.set(null);
      },
      error:() => {
        if (revision !== this.revision) return;
        this.loading.set(false);
        this.listError.set('No se pudieron actualizar las notificaciones. Los pendientes siguen guardados; podés seguir vendiendo.');
      },
    });
  }
  protected validate(task: FiscalTask): void {
    if (this.busyId()) return;
    this.busyId.set(task.saleId);this.actionError.set(null);this.message.set(null);
    this.fiscal.issue(task.saleId).pipe(takeUntilDestroyed(this.destroy)).subscribe({
      next:document => {
        this.busyId.set(null);
        if (document.status === 'Authorized') {
          this.message.set('Comprobante autorizado. Ya podés abrirlo.');
          this.switchView(true);
        } else {
          this.actionError.set(document.status === 'Rejected'
            ? 'ARCA rechazó el comprobante. Códigos: '+(document.errorCodes ?? 'sin detalle')+'. La venta sigue registrada.'
            : 'ARCA todavía no confirmó el comprobante. Queda pendiente; podés seguir vendiendo.');
          this.load(true);
        }
      },
      error:(error) => {
        this.busyId.set(null);
        this.actionError.set(error?.error?.error?.code === 'ARCA_SIMULATED_DISCONNECTION'
          ? 'ARCA sin conexión (simulación). Apagá la desconexión en el simulador y volvé a validar. La venta sigue guardada.'
          : error?.error?.error?.code === 'ARCA_SIMULATION_UNAVAILABLE'
            ? 'No se pudo confirmar el estado del simulador de ARCA. Revisá el interruptor antes de reintentar. La venta sigue guardada.'
            : error?.error?.error?.code === 'FISCAL_RECEIVER_IS_ISSUER'
          ? 'El CUIT del receptor coincide con el emisor. ARCA no permite emitir ese comprobante. La venta sigue registrada; revisá el receptor fiscal.'
          : 'ARCA todavía no pudo confirmar el comprobante. Queda pendiente; podés seguir vendiendo.');
        this.load(true);
      },
    });
  }
  protected async preview(task: FiscalTask): Promise<void> {
    if (this.busyId() || task.status !== 'Authorized') return;
    this.busyId.set(task.saleId);this.actionError.set(null);
    const opening = this.openingRevision;
    const canOpen = () => !this.destroy.destroyed && this.opened() && opening === this.openingRevision;
    try {
      const document = await firstValueFrom(this.client.document(task.saleId));
      if (!canOpen()) return;
      await this.receipts.previewStored({...document, copyScope:'fiscalInbox'}, true, canOpen);
    } catch {
      this.actionError.set('No se pudo abrir el comprobante. Conserva su autorización; podés reintentar.');
    } finally { this.busyId.set(null); }
  }
  protected date(value: string): string {
    return new Date(value).toLocaleString('es-AR',{timeZone:'America/Argentina/Buenos_Aires',
      day:'2-digit',month:'2-digit',year:'numeric',hour:'2-digit',minute:'2-digit',hour12:false});
  }
  protected money(value: number): string {
    return value.toLocaleString('es-AR',{style:'currency',currency:'ARS'});
  }
  protected state(task: FiscalTask): string {
    return task.status === 'Authorized' ? 'Autorizado' : task.status === 'Rejected'
      ? 'Rechazado por ARCA' : task.status === 'NeedsReconciliation' || task.status === 'Prepared'
        ? 'Verificar respuesta de ARCA' : 'Pendiente de emisión';
  }
}
