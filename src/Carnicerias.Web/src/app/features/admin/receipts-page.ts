import {ArgentinaDateInputDirective} from '../../shared/argentina-date-input.directive';
import { AutocompleteDirective, SearchGridDirective } from '../../shared/autocomplete.directive';
import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, inject, OnInit, signal , viewChildren} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { CompanyBrand } from '../../core/company/company-brand';
import { AdminAreaTabs } from './admin-area-tabs';
import { AdminOrganizationClient, AdminBranch } from '../../core/admin/admin-organization-client';
import {
  AdminReceiptClient,
  AdminReceiptItem,
  AdminReceiptPage,
  ReceiptKind,
} from '../../core/admin/admin-receipt-client';
import { CurrentSession, SessionClient } from '../../core/session/session-client';
import { ReceiptPdfClient, StoredReceiptDocument } from '../../core/sales/receipt-pdf-client';

type OutputAction = 'preview' | 'print' | 'pdf';
@Component({
  selector: 'app-receipts-page',
  imports: [ArgentinaDateInputDirective,
    AutocompleteDirective,
    SearchGridDirective,
    RouterLink,
    CompanyBrand,
    AdminAreaTabs,
    DatePipe,
    DecimalPipe,
  ],
  templateUrl: './receipts-page.html',
  styleUrls: ['./admin-page.scss', './categories-page.scss', './receipts-page.scss'],
})
export class ReceiptsPage implements OnInit {
  private readonly dateInputs=viewChildren(ArgentinaDateInputDirective);
  private readonly client = inject(AdminReceiptClient);
  private readonly sessions = inject(SessionClient);
  private readonly organization = inject(AdminOrganizationClient);
  private readonly router = inject(Router);
  private readonly output = inject(ReceiptPdfClient);
  private readonly destroy = inject(DestroyRef);
  private revision = 0;
  protected readonly session = signal<CurrentSession | null>(null);
  protected readonly branches = signal<readonly AdminBranch[]>([]);
  protected readonly data = signal<AdminReceiptPage | null>(null);
  protected readonly selectedReceipt = signal<AdminReceiptItem | null>(null);
  protected readonly receiptSearchValue = (item: AdminReceiptItem): string => this.reference(item) || item.customer;
  protected readonly receiptSuggestion = (item: AdminReceiptItem): string => [this.title(item),this.reference(item),item.returnNumber?'Devolución '+item.returnNumber:'',item.customer,item.document,new Date(item.date).toLocaleString('es-AR',{timeZone:'America/Argentina/Buenos_Aires',day:'2-digit',month:'2-digit',year:'numeric',hour:'2-digit',minute:'2-digit',hour12:false}),item.total.toLocaleString('es-AR',{style:'currency',currency:'ARS'})].filter(Boolean).join(' · ');
  protected readonly search = signal('');
  protected readonly kind = signal<ReceiptKind | ''>('');
  protected readonly branchId = signal('');
  protected readonly from = signal('');
  protected readonly to = signal('');
  protected readonly page = signal(1);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly message = signal<string | null>(null);
  protected readonly busyId = signal<string | null>(null);
  ngOnInit(): void {
    this.sessions
      .current()
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe({
        next: (session) => {
          if (!session.context?.permissions.includes('organization.manage')) {
            void this.router.navigateByUrl('/');
            return;
          }
          this.session.set(session);
          this.organization
            .branches(session.context.companyId)
            .pipe(takeUntilDestroyed(this.destroy))
            .subscribe({
              next: (rows) => this.branches.set(rows),
              error: () => this.error.set('No se pudieron consultar las sucursales.'),
            });
          this.load();
        },
        error: () => void this.router.navigateByUrl('/'),
      });
  }
  protected value(event: Event): string {
    return (event.target as HTMLInputElement).value;
  }
  protected selectKind(event: Event): void {
    this.kind.set(this.value(event) as ReceiptKind | '');
  }
  protected apply(event?: Event): void {
    event?.preventDefault();
    if (event?.currentTarget instanceof HTMLFormElement)
      event.currentTarget.querySelector<HTMLInputElement>('#receipt-search')?.focus();
    if (this.from() && this.to() && this.from() > this.to()) {
      this.error.set('La fecha final debe ser igual o posterior a la inicial.');
      return;
    }
    this.page.set(1);
    this.load();
  }
  protected load(): void {
    if(this.dateInputs().some(input=>!input.validateAndReport())){this.error.set('Revisá las fechas: usá día/mes/año y una fecha válida.');return;}
    this.selectedReceipt.set(null);
    const revision = ++this.revision;
    this.loading.set(true);
    this.error.set(null);
    this.message.set(null);
    this.client
      .list({
        search: this.search(),
        kind: this.kind(),
        branchId: this.branchId(),
        from: this.from(),
        to: this.to(),
        page: this.page(),
      })
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe({
        next: (data) => {
          if (revision !== this.revision) return;
          this.data.set(data);
          this.loading.set(false);
        },
        error: () => {
          if (revision !== this.revision) return;
          this.loading.set(false);
          this.data.set(null);
          this.error.set(
            'No se pudieron consultar los comprobantes. Revisá los filtros y reintentá.',
          );
        },
      });
  }
  protected changePage(delta: number): void {
    const next = this.page() + delta;
    if (
      next < 1 ||
      this.loading() ||
      (delta > 0 && this.page() * 30 >= (this.data()?.totalItems ?? 0))
    )
      return;
    this.page.set(next);
    this.load();
  }
  protected title(item: AdminReceiptItem): string {
    if(item.kind==='creditNote'&&item.voucherType==null&&item.status==='internalNote')return 'Nota de crédito no fiscal';
    if(item.kind!=='nonFiscalTicket'&&item.status==='notAuthorized')return 'Venta sin autorización fiscal';
    const letter = item.voucherType === 1 || item.voucherType === 3 ? 'A' : 'B';
    return item.kind === 'creditNote'
      ? 'Nota de crédito ' + letter
      : item.kind === 'electronicInvoice'
        ? 'Factura ' + letter
        : item.kind === 'fiscalTicket'
          ? 'Ticket fiscal ' + letter
          : 'Ticket no fiscal';
  }
  protected reference(item: AdminReceiptItem): string {
    return item.pointOfSale != null && item.number != null
      ? String(item.pointOfSale).padStart(5, '0') + '-' + String(item.number).padStart(8, '0')
      : '';
  }
  protected state(item: AdminReceiptItem): string {
    return item.canReprint
      ? 'Disponible'
      : item.status === 'notAuthorized'
        ? 'Sin autorización fiscal'
        : 'Datos históricos incompletos';
  }
  protected act(item: AdminReceiptItem, action: OutputAction): void {
    if (!item.canReprint || this.busyId()) return;
    this.busyId.set(item.id);
    this.error.set(null);
    this.message.set(null);
    this.client
      .document(item)
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe({
        next: (detail) => {
          void this.deliver(detail, action)
            .then((message) => this.message.set(message))
            .catch((error: unknown) =>
              this.error.set(
                error instanceof Error
                  ? error.message
                  : 'No se pudo generar la copia. Podés reintentar.',
              ),
            )
            .finally(() => this.busyId.set(null));
        },
        error: () => {
          this.busyId.set(null);
          this.error.set(
            'No se pudo recuperar el comprobante autorizado y sus datos originales. Actualizá la consulta.',
          );
        },
      });
  }
  private async deliver(detail: StoredReceiptDocument, action: OutputAction): Promise<string> {
    if (action === 'preview') {
      await this.output.previewStored(detail);
      return 'Copia abierta en el visor.';
    }
    if (action === 'print') {
      const result = await this.output.printStored(detail);
      return result.status === 'dialogOpened' ? 'Se abrió el diálogo de impresión de Chrome.' : result.status === 'submitted'
        ? 'Copia enviada a la cola de impresión.'
        : 'Impresión cancelada.';
    }
    await this.output.saveStored(detail);
    return 'Copia PDF descargada.';
  }
}
