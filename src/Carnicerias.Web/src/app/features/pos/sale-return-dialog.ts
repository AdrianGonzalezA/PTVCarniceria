import {ArgentinaDateInputDirective} from '../../shared/argentina-date-input.directive';
import { AutocompleteDirective, SearchGridDirective } from '../../shared/autocomplete.directive';
import { ReceiptPdfClient } from '../../core/sales/receipt-pdf-client';
import { Component, computed, DestroyRef, inject, OnInit, output, signal , viewChildren} from '@angular/core';
import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable } from 'rxjs';
import { AdminDetailDialog } from '../admin/admin-detail-dialog';
import { LocalizedDecimalInputDirective } from '../../shared/localized-decimal-input.directive';
import { parseLocalizedDecimal } from '../../shared/localized-decimal';
import {
  SaleReturnClient,
  ReturnSale,
  ReturnSaleSummary,
  RecentSaleReturn,
  SaleReturnRecord,
  ReturnPreview,
  ReturnCreateRequest,
  ReturnLineChoice,
} from '../../core/sales/sale-return-client';

@Component({
  selector: 'app-sale-return-dialog',
  imports: [ArgentinaDateInputDirective,
    AutocompleteDirective,
    SearchGridDirective,
    AdminDetailDialog,
    DatePipe,
    LocalizedDecimalInputDirective,
  ],
  templateUrl: './sale-return-dialog.html',
  styleUrl: './sale-return-dialog.scss',
})
export class SaleReturnDialog implements OnInit {
  private readonly dateInputs=viewChildren(ArgentinaDateInputDirective);
  readonly closed = output<void>();
  readonly changed = output<void>();
  private readonly client = inject(SaleReturnClient);
  private readonly receipts = inject(ReceiptPdfClient);
  private readonly destroy = inject(DestroyRef);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly searchText = signal('');
  protected readonly from = signal('');
  protected readonly to = signal('');
  protected readonly sales = signal<ReturnSaleSummary[]>([]);
  protected readonly recent = signal<RecentSaleReturn[]>([]);
  protected readonly related = signal<RecentSaleReturn[]>([]);
  protected readonly relatedLoading = signal(false);
  protected readonly relatedLoaded = signal(false);
  protected readonly relatedMore = signal(false);
  protected readonly sale = signal<ReturnSale | null>(null);
  protected readonly returned = signal<SaleReturnRecord | null>(null);
  protected readonly preview = signal<ReturnPreview | null>(null);
  protected readonly reason = signal('');
  protected readonly quantities = signal<Record<string, string>>({});
  protected readonly restock = signal<Record<string, boolean>>({});
  protected readonly refundAmounts = signal<Record<string, string>>({});
  protected readonly accountAmount = signal('');
  protected readonly proofs = signal<Record<string, string>>({});
  protected readonly acknowledged = signal<Record<string, boolean>>({});
  protected readonly pendingCreate = signal<ReturnCreateRequest | null>(null);
  protected readonly assigned = computed(
    () =>
      Object.values(this.refundAmounts()).reduce(
        (sum, v) => sum + Math.round((parseLocalizedDecimal(v, 2) ?? 0) * 100),
        0,
      ) + Math.round((parseLocalizedDecimal(this.accountAmount(), 2) ?? 0) * 100),
  );
  protected readonly distributionBalanced = computed(
    () => !!this.preview() && this.assigned() === Math.round(this.preview()!.total * 100),
  );
  protected readonly canCreate = computed(
    () =>
      !!this.preview() &&
      this.reason().trim().length >= 5 &&
      this.reason().trim().length <= 240 &&
      this.assigned() === Math.round(this.preview()!.total * 100) &&
      this.validDistribution() &&
      this.relatedLoaded(),
  );
  protected readonly fiscalReady = computed(
    () =>
      !!this.returned() &&
      (!this.returned()!.fiscalRequired || this.returned()!.fiscalStatus === 'Authorized'),
  );
  protected readonly canComplete = computed(
    () =>
      !!this.returned() &&
      !this.returned()!.completedAtUtc &&
      !this.returned()!.canceledAtUtc &&
      this.fiscalReady() &&
      this.returned()!.refunds.every((r) => r.status === 'Completed'),
  );
  protected readonly canCancel = computed(
    () =>
      !!this.returned() &&
      !this.returned()!.completedAtUtc &&
      !this.returned()!.canceledAtUtc &&
      ['NotRequired', 'NotRequested', 'Rejected'].includes(this.returned()!.fiscalStatus) &&
      this.returned()!.refunds.every((r) => r.status === 'Pending'),
  );
  ngOnInit(): void {
    this.search();
    this.loadRecent();
  }
  protected input(event: Event): string {
    return (event.target as HTMLInputElement).value;
  }
  protected checked(event: Event): boolean {
    return (event.target as HTMLInputElement).checked;
  }
  private searchRevision = 0;
  protected search(): void {
    if(this.dateInputs().some(input=>!input.validateAndReport())){this.error.set('Revisá las fechas: usá día/mes/año y una fecha válida.');return;}
    const revision = ++this.searchRevision;
    this.busy.set(true);
    this.error.set(null);
    this.client
      .sales(this.searchText(), this.from(), this.to())
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe({
        next: (rows) => {
          if (revision !== this.searchRevision) return;
          this.sales.set(rows);
          this.busy.set(false);
        },
        error: (e) => {
          if (revision !== this.searchRevision) return;
          this.busy.set(false);
          this.error.set(this.message(e));
        },
      });
  }
  private loadRecent(): void {
    this.client
      .recent()
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe({
        next: (r) => this.recent.set(r),
        error: () =>
          this.error.set(
            'No se pudieron cargar las devoluciones recientes. Reintentá la consulta antes de registrar otra.',
          ),
      });
  }
  protected selectSale(id: string): void {
    this.run(this.client.sale(id), (sale) => {
      this.sale.set(sale);
      this.related.set([]);
      this.relatedLoading.set(false);
      this.relatedLoaded.set(false);
      this.loadRelated();
      this.returned.set(null);
      this.quantities.set({});
      this.restock.set({});
      this.preview.set(null);
      this.reason.set('');
      this.pendingCreate.set(null);
    });
  }
  protected loadRelated(): void {
    const sale = this.sale();
    if (!sale || this.relatedLoading()) return;
    this.relatedLoading.set(true);
    this.client
      .recent(sale.id, this.related().length)
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe({
        next: (rows) => {
          if (this.sale()?.id !== sale.id) return;
          this.relatedLoading.set(false);
          this.relatedLoaded.set(true);
          this.related.update((old) => [...old, ...rows]);
          this.relatedMore.set(rows.length === 30);
        },
        error: () => {
          if (this.sale()?.id !== sale.id) return;
          this.relatedLoading.set(false);
          this.error.set(
            'No se pudieron cargar las devoluciones de esta venta. Volvé a seleccionarla antes de registrar otra.',
          );
        },
      });
  }
  protected openRecent(id: string): void {
    this.run(this.client.get(id), (r) => {
      this.returned.set(r);
      this.sale.set(null);
      this.pendingCreate.set(null);
    });
  }
  protected updateQuantity(id: string, event: Event): void {
    if (this.pendingCreate()) return;
    this.quantities.update((q) => ({ ...q, [id]: this.input(event) }));
    this.preview.set(null);
  }
  protected updateRestock(id: string, event: Event): void {
    if (this.pendingCreate()) return;
    this.restock.update((q) => ({ ...q, [id]: this.checked(event) }));
    this.preview.set(null);
  }
  protected chooseAll(): void {
    if (this.pendingCreate()) return;
    this.quantities.set(
      Object.fromEntries(this.sale()!.lines.map((l) => [l.id, String(l.availableQuantity)])),
    );
    this.preview.set(null);
  }
  private validDistribution(): boolean {
    const sale = this.sale();
    if (!sale) return false;
    const account = parseLocalizedDecimal(this.accountAmount(), 2) ?? 0;
    return (
      account >= 0 &&
      account <= sale.accountAvailable &&
      sale.payments.every((p) => {
        const amount = parseLocalizedDecimal(this.refundAmounts()[p.id] ?? '', 2) ?? 0;
        return amount >= 0 && amount <= p.available;
      })
    );
  }
  private choices(): ReturnLineChoice[] {
    return (this.sale()?.lines ?? [])
      .map((l) => ({
        saleLineId: l.id,
        quantity: parseLocalizedDecimal(this.quantities()[l.id] ?? '', 3) ?? 0,
        restock: this.restock()[l.id] ?? false,
      }))
      .filter((l) => l.quantity > 0);
  }
  protected calculate(): void {
    const sale = this.sale();
    if (!sale || !this.choices().length) {
      this.error.set('Indicá al menos un artículo y su cantidad a devolver.');
      return;
    }
    this.run(this.client.preview(sale.id, this.choices()), (preview) => {
      this.preview.set(preview);
      this.suggestRefunds(preview.total);
    });
  }
  private suggestRefunds(total: number): void {
    const sale = this.sale()!;
    const options = [
      ...sale.payments.map((p) => ({ id: p.id, available: p.available })),
      { id: 'account', available: sale.accountAvailable },
    ];
    const capacity = options.reduce((s, p) => s + p.available, 0);
    let previous = 0,
      cumulative = 0;
    const amounts: Record<string, string> = {};
    for (const p of options) {
      cumulative += p.available;
      const allocated =
        capacity > 0 ? Math.round(((total * cumulative) / capacity) * 100) - previous : 0;
      previous += allocated;
      amounts[p.id] = allocated ? String(allocated / 100) : '';
    }
    this.accountAmount.set(amounts['account'] ?? '');
    delete amounts['account'];
    this.refundAmounts.set(amounts);
  }
  protected updateRefund(id: string, event: Event): void {
    this.refundAmounts.update((p) => ({ ...p, [id]: this.input(event) }));
  }
  protected updateProof(id: string, event: Event): void {
    this.proofs.update((p) => ({ ...p, [id]: this.input(event) }));
  }
  protected updateAcknowledgement(id: string, event: Event): void {
    this.acknowledged.update((p) => ({ ...p, [id]: this.checked(event) }));
  }
  protected create(): void {
    if (!this.pendingCreate() && !this.canCreate()) return;
    const request = this.pendingCreate() ?? {
      operationId: crypto.randomUUID(),
      saleId: this.sale()!.id,
      reason: this.reason().trim(),
      expectedTotal: this.preview()!.total,
      lines: this.choices(),
      refunds: this.sale()!
        .payments.map((p) => ({
          salePaymentId: p.id,
          amount: parseLocalizedDecimal(this.refundAmounts()[p.id] ?? '', 2) ?? 0,
        }))
        .filter((p) => p.amount > 0),
      accountAmount: parseLocalizedDecimal(this.accountAmount(), 2) ?? 0,
    };
    this.pendingCreate.set(request);
    this.run(
      this.client.create(request),
      (r) => {
        this.pendingCreate.set(null);
        this.returned.set(r);
        this.changed.emit();
        this.loadRecent();
      },
      (e) => {
        if (
          e.status === 400 ||
          (e.status === 409 && e.error?.error?.code !== 'RETURN_OPERATION_CHANGED')
        )
          this.pendingCreate.set(null);
      },
    );
  }
  protected perform(action: 'credit-note' | 'complete' | 'cancel'): void {
    const r = this.returned();
    if (!r) return;
    this.run(this.client.action(r.id, action), (result) => {
      this.returned.set(result);
      this.changed.emit();
      this.loadRecent();
    });
  }
  protected previewInternalNote(): void {
    const returned=this.returned();
    if(!returned || returned.fiscalRequired || !returned.completedAtUtc || returned.canceledAtUtc || this.busy())return;
    this.busy.set(true);this.error.set(null);
    this.client.internalNoteReceipt(returned.id).pipe(takeUntilDestroyed(this.destroy)).subscribe({
      next:detail=>{
        const canOpen=()=>!this.destroy.destroyed&&this.returned()?.id===returned.id;
        if(!canOpen())return;
        void this.receipts.previewStored({...detail,copyScope:'posReturn'},true,canOpen)
          .catch(()=>this.error.set('No se pudo abrir la nota de crédito no fiscal. La devolución sigue guardada; podés reintentar.'))
          .finally(()=>this.busy.set(false));
      },
      error:e=>{this.busy.set(false);this.error.set(this.message(e));},
    });
  }
  protected previewCreditNote(): void {
    const returned = this.returned();
    if (!returned || returned.fiscalStatus !== 'Authorized' || this.busy()) return;
    this.busy.set(true);
    this.error.set(null);
    this.client
      .creditNoteReceipt(returned.id)
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe({
        next: (detail) => {
          void this.receipts
            .previewCreditNote(detail)
            .catch(() =>
              this.error.set(
                'No se pudo abrir la nota de crédito. El comprobante y los reintegros guardados se conservan; podés reintentar.',
              ),
            )
            .finally(() => this.busy.set(false));
        },
        error: (e) => {
          this.busy.set(false);
          this.error.set(this.message(e));
        },
      });
  }
  protected confirmRefund(id: string): void {
    const r = this.returned();
    if (!r) return;
    const refund = r.refunds.find((p) => p.id === id)!;
    const manual = refund.method !== 'mercadoPago';
    if (
      manual &&
      (!this.acknowledged()[id] ||
        (refund.method !== 'cash' && (this.proofs()[id]?.trim().length ?? 0) < 3))
    )
      return;
    this.run(this.client.refund(r.id, id, manual, this.proofs()[id] ?? null), (result) => {
      this.returned.set(result);
      this.changed.emit();
    });
  }
  protected reset(): void {
    if (this.busy()) return;
    this.sale.set(null);
    this.returned.set(null);
    this.preview.set(null);
    this.pendingCreate.set(null);
    this.error.set(null);
    this.search();
    this.loadRecent();
  }
  protected proofValue(id: string): string {
    return this.proofs()[id] ?? '';
  }
  protected money(value: number): string {
    return new Intl.NumberFormat('es-AR', { style: 'currency', currency: 'ARS' }).format(value);
  }
  protected method(value: string): string {
    return (
      (
        {
          cash: 'Efectivo',
          debit: 'Débito',
          credit: 'Crédito',
          transfer: 'Transferencia',
          cheque: 'Cheque',
          mercadoPago: 'Mercado Pago', clover: 'Clover',
        } as Record<string, string>
      )[value] ?? value
    );
  }
  private run<T>(
    request: Observable<T>,
    accept: (value: T) => void,
    onError?: (error: HttpErrorResponse) => void,
  ): void {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set(null);
    request.pipe(takeUntilDestroyed(this.destroy)).subscribe({
      next: (value) => {
        this.busy.set(false);
        accept(value);
      },
      error: (e) => {
        this.busy.set(false);
        onError?.(e);
        this.error.set(this.message(e));
      },
    });
  }
  private message(error: HttpErrorResponse): string {
    if (error.status === 401 || error.status === 403)
      return 'Tu sesión no tiene permiso para operar devoluciones. Consultá al responsable.';
    const code = error.error?.error?.code;
    const messages: Record<string, string> = {
      RETURN_QUANTITY_INVALID:
        'La cantidad supera lo disponible, no es válida para la unidad o intenta reponer una pieza incompleta.',
      RETURN_PAYMENT_LIMIT: 'El reintegro supera el saldo disponible de ese pago.',
      RETURN_ACCOUNT_LIMIT: 'El ajuste supera lo aplicado a la cuenta del cliente.',
      RETURN_SETTLEMENT_MISMATCH:
        'Distribuí el total a devolver entre los medios originales y la cuenta corriente.',
      RETURN_AMOUNT_CHANGED:
        'El saldo de la venta cambió. Volvé a buscarla y calculá la devolución.',
      RETURN_CHANGED_RELOAD: 'Otra operación cambió los saldos. Recargá los datos y reintentá.',
      RETURN_ORIGINAL_FISCAL_DOCUMENT_REQUIRED:
        'Primero debe autorizarse o conciliarse el comprobante original.',
      RETURN_OPEN_CASH_REQUIRED: 'Se necesita una caja abierta para realizar esta operación.',
      RETURN_TERMINAL_REQUIRED: 'Esta operación se realiza desde una caja del POS.',
      RETURN_CASH_INSUFFICIENT:
        'La caja no tiene efectivo disponible suficiente para este reintegro.',
      RETURN_FISCAL_RECONCILIATION_PENDING:
        'La autorización de la NC quedó pendiente de conciliación. No emitas otra ni devuelvas dinero nuevamente.',
      RETURN_ARCA_SIMULATION_UNAVAILABLE: 'No se pudo confirmar el estado del simulador de ARCA. Revisá el interruptor antes de reintentar.',
      RETURN_ARCA_SIMULATED_DISCONNECTION: 'ARCA sin conexión (simulación). Apagá la desconexión en el simulador y reintentá la nota de crédito.',
      RETURN_FISCAL_UNAVAILABLE:
        'No se pudo consultar ARCA. La devolución sigue guardada para reintentar.',
      RETURN_PROVIDER_RECONCILIATION_REQUIRED:
        'El reintegro requiere consulta o conciliación con Mercado Pago. No lo repitas por otro medio.',
      RETURN_GATEWAY_REFERENCE_MISSING:
        'No se pudo identificar de forma única el pago original de Mercado Pago.',
      RETURN_GATEWAY_NOT_CONFIGURED:
        'Mercado Pago no está configurado para consultar este reintegro.',
      RETURN_CANNOT_CANCEL:
        'La devolución ya tiene un comprobante o un reintegro en proceso y no puede descartarse.',
      RETURN_NOT_READY: 'Todavía falta autorizar la NC o confirmar todos los reintegros.',
      RETURN_STOCK_LOCKED:
        'El stock está siendo conciliado. La devolución sigue guardada para finalizar después.',
      RETURN_IN_PROGRESS:
        'Otra solicitud está procesando esta devolución. Consultá de nuevo en unos segundos.',
      RETURN_FISCAL_REQUEST_IN_PROGRESS:
        'La nota de crédito se está procesando. Esperá y consultá nuevamente.',
    };
    return (
      messages[code] ??
      (this.pendingCreate()
        ? 'No se pudo confirmar la respuesta. Usá Reintentar registro sin cambiar los datos; la solicitud puede haber quedado guardada.'
        : 'No se pudo completar la operación. Los movimientos confirmados se conservan; consultá y reintentá.')
    );
  }
}
