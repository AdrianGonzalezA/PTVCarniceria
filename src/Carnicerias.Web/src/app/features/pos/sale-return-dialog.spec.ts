import { ReceiptPdfClient } from '../../core/sales/receipt-pdf-client';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SaleReturnDialog } from './sale-return-dialog';

describe('SaleReturnDialog', () => {
  beforeEach(() =>
    TestBed.configureTestingModule({
      imports: [SaleReturnDialog],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }),
  );
  afterEach(() => TestBed.inject(HttpTestingController).verify());
  function open(recent: unknown[] = []) {
    const fixture = TestBed.createComponent(SaleReturnDialog);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/pos/returns/sales').flush([
      {
        id: 'sale1',
        date: '2026-12-07T12:00:00Z',
        total: 100,
        customer: 'Ana DEMO',
        receipt: '00099-00000029',
        fiscal: false,
      },
    ]);
    http.expectOne('/api/pos/returns').flush(recent);
    fixture.detectChanges();
    return { fixture, http, page: fixture.nativeElement as HTMLElement };
  }
  const sale = {
    id: 'sale1',
    total: 100,
    date: '2026-12-07T12:00:00Z',
    customer: 'Ana DEMO',
    receipt: '00099-00000029',
    fiscalRequired: false,
    originalAuthorized: false,
    accountAvailable: 0,
    lines: [
      {
        id: 'line1',
        code: '001',
        name: 'Asado',
        unit: 'kg',
        quantity: 2,
        unitPrice: 50,
        total: 100,
        returnedQuantity: 0,
        returnedAmount: 0,
        availableQuantity: 2,
        unitSale: false,
        trackedPiece: false,
      },
    ],
    payments: [{ id: 'pay1', method: 'cash', amount: 100, available: 100 }],
  };
  it('opens with read-only sale search and pending returns', () => {
    const { page, http } = open();
    expect(page.textContent).toContain('Devoluciones y notas de crédito');
    expect(page.textContent).toContain('Ana DEMO');
    http.expectNone((r) => r.method === 'POST');
  });
  it('previews original sale quantities before creating a return and never restocks by default', () => {
    const { fixture, http, page } = open();
    page.querySelector<HTMLButtonElement>('.return-sale-option')!.click();
    http.expectOne('/api/pos/returns/sales/sale1').flush(sale);
    http
      .expectOne('/api/pos/returns?saleId=sale1')
      .flush([{ id: 'old-return', number: 42, reason: 'Solicitud antigua', total: 10 }]);
    fixture.detectChanges();
    const quantity = page.querySelector<HTMLInputElement>('#return-quantity-line1')!;
    quantity.value = '0,5';
    quantity.dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();
    expect(page.querySelector<HTMLInputElement>('#return-restock-line1')!.checked).toBe(false);
    expect(page.querySelector('.return-related-option')?.textContent).toContain(
      'Solicitud antigua',
    );
    page.querySelector<HTMLButtonElement>('.return-preview-button')!.click();
    const preview = http.expectOne('/api/pos/returns/preview');
    expect(preview.request.body).toEqual({
      saleId: 'sale1',
      lines: [{ saleLineId: 'line1', quantity: 0.5, restock: false }],
    });
    preview.flush({
      total: 25,
      lines: [
        {
          saleLineId: 'line1',
          quantity: 0.5,
          restock: false,
          total: 25,
          taxableBase: 0,
          taxAmount: 0,
        },
      ],
    });
    fixture.detectChanges();
    expect(page.textContent).toContain('25,00');
    http.expectNone((r) => r.method === 'POST' && r.url === '/api/pos/returns');
  });
  it('balances and submits the displayed large mixed refunds without changing their amounts', () => {
    const { fixture, http, page } = open();
    page.querySelector<HTMLButtonElement>('.return-sale-option')!.click();
    const payments = [
      { id: 'cash1', method: 'cash', amount: 50000, available: 50000 },
      { id: 'transfer1', method: 'transfer', amount: 398.7, available: 398.7 },
      { id: 'mp1', method: 'mercadoPago', amount: 19000, available: 19000 },
      { id: 'debit1', method: 'debit', amount: 10000, available: 10000 },
    ];
    http.expectOne('/api/pos/returns/sales/sale1').flush({
      ...sale,
      total: 79398.7,
      lines: [{ ...sale.lines[0], quantity: 2, availableQuantity: 2, total: 79398.7 }],
      payments,
    });
    http.expectOne('/api/pos/returns?saleId=sale1').flush([]);
    fixture.detectChanges();
    Array.from(page.querySelectorAll('button'))
      .find((b) => b.textContent?.includes('Seleccionar todo'))!
      .click();
    fixture.detectChanges();
    page.querySelector<HTMLButtonElement>('.return-preview-button')!.click();
    const preview = http.expectOne('/api/pos/returns/preview');
    expect(preview.request.body.lines[0].quantity).toBe(2);
    preview.flush({ total: 79398.7, lines: [] });
    fixture.detectChanges();
    const reason = page.querySelector<HTMLInputElement>('#return-reason')!;
    reason.value = 'Devolución de prueba';
    reason.dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();
    expect(page.querySelector<HTMLInputElement>('#return-payment-cash1')!.value).toBe('50.000,00');
    const button = page.querySelector<HTMLButtonElement>('.return-create-button')!;
    expect(button.disabled).toBe(false);
    button.click();
    const request = http.expectOne('/api/pos/returns');
    expect(request.request.body.expectedTotal).toBe(79398.7);
    expect(request.request.body.refunds).toEqual(
      payments.map((p) => ({ salePaymentId: p.id, amount: p.amount })),
    );
    request.flush(
      { error: { code: 'RETURN_CHANGED_RELOAD' } },
      { status: 409, statusText: 'Conflict' },
    );
  });
  it('selects quantities above a thousand without dropping their line', () => {
    const { fixture, http, page } = open();
    page.querySelector<HTMLButtonElement>('.return-sale-option')!.click();
    http
      .expectOne('/api/pos/returns/sales/sale1')
      .flush({ ...sale, lines: [{ ...sale.lines[0], quantity: 1350, availableQuantity: 1350 }] });
    http.expectOne('/api/pos/returns?saleId=sale1').flush([]);
    fixture.detectChanges();
    Array.from(page.querySelectorAll('button'))
      .find((b) => b.textContent?.includes('Seleccionar todo'))!
      .click();
    fixture.detectChanges();
    page.querySelector<HTMLButtonElement>('.return-preview-button')!.click();
    const request = http.expectOne('/api/pos/returns/preview');
    expect(request.request.body.lines[0].quantity).toBe(1350);
    request.flush({ total: 100, lines: [] });
  });
  it('keeps fiscal returns blocked when the original invoice has no authorization and explains why', () => {
    const { fixture, http, page } = open();
    page.querySelector<HTMLButtonElement>('.return-sale-option')!.click();
    http
      .expectOne('/api/pos/returns/sales/sale1')
      .flush({ ...sale, fiscalRequired: true, originalAuthorized: false });
    http.expectOne('/api/pos/returns?saleId=sale1').flush([]);
    fixture.detectChanges();
    expect(page.textContent).toContain('no tiene un comprobante original autorizado guardado');
    const quantity = page.querySelector<HTMLInputElement>('#return-quantity-line1')!;
    quantity.value = '1';
    quantity.dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();
    page.querySelector<HTMLButtonElement>('.return-preview-button')!.click();
    http.expectOne('/api/pos/returns/preview').flush({ total: 50, lines: [] });
    fixture.detectChanges();
    const reason = page.querySelector<HTMLInputElement>('#return-reason')!;
    reason.value = 'Devolución de prueba';
    reason.dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();
    expect(page.querySelector<HTMLButtonElement>('.return-create-button')!.disabled).toBe(true);
    http.expectNone((r) => r.method === 'POST' && r.url === '/api/pos/returns');
  });
  it('opens a completed non-fiscal credit note without contacting ARCA or repeating refunds', async () => {
    const preview=vi.fn().mockResolvedValue(undefined);
    TestBed.overrideProvider(ReceiptPdfClient,{useValue:{previewStored:preview}});
    const record={id:'return-internal',number:53,saleId:'sale1',total:25,reason:'Devolución de prueba',
      createdAtUtc:'2026-12-11T13:36:00Z',completedAtUtc:'2026-12-11T13:37:00Z',canceledAtUtc:null,
      accountAmount:0,customer:'Ana DEMO',fiscalRequired:false,fiscalStatus:'NotRequired',fiscal:null,
      lines:[],refunds:[]};
    const {fixture,http,page}=open([record]);
    page.querySelector<HTMLButtonElement>('.return-recent-option')!.click();
    http.expectOne('/api/pos/returns/return-internal').flush(record);fixture.detectChanges();
    const button=page.querySelector<HTMLButtonElement>('.return-preview-internal-note-button');
    expect(button).not.toBeNull();button!.click();
    const request=http.expectOne('/api/pos/returns/return-internal/internal-note-receipt');
    expect(request.request.method).toBe('GET');
    const detail={sale:{id:'sale1',total:25},fiscal:null,internalNote:{returnId:'return-internal',number:53,reason:record.reason},branch:'Alta Córdoba',terminal:'Caja 1',cashier:'demo',copyScope:'posReturn'};
    request.flush(detail);await vi.waitFor(()=>expect(preview).toHaveBeenCalled());
    http.expectNone(r=>r.method==='POST');
  });
  it('opens an authorized NC without issuing it again or repeating any refund', async () => {
    const preview = vi.fn().mockResolvedValue(undefined);
    TestBed.overrideProvider(ReceiptPdfClient, { useValue: { previewCreditNote: preview } });
    const record = {
      id: 'return-nc',
      number: 26,
      saleId: 'sale1',
      total: 25,
      reason: 'Se arrepintió',
      createdAtUtc: '2026-12-09T11:00:00Z',
      completedAtUtc: null,
      canceledAtUtc: null,
      accountAmount: 0,
      customer: 'Consumidor final',
      fiscalRequired: true,
      fiscalStatus: 'Authorized',
      fiscal: {
        id: 'nc',
        pointOfSale: 99,
        voucherType: 8,
        number: 1,
        cae: '86491146762477',
        caeExpiry: '2026-12-19',
      },
      lines: [],
      refunds: [{ id: 'refund1', method: 'cash', amount: 25, status: 'Pending' }],
    };
    const { fixture, http, page } = open([record]);
    page.querySelector<HTMLButtonElement>('.return-recent-option')!.click();
    http.expectOne('/api/pos/returns/return-nc').flush(record);
    fixture.detectChanges();
    const button = page.querySelector<HTMLButtonElement>('.return-preview-credit-note-button');
    expect(button).not.toBeNull();
    button!.click();
    const request = http.expectOne('/api/pos/returns/return-nc/credit-note-receipt');
    expect(request.request.method).toBe('GET');
    expect(request.request.withCredentials).toBe(true);
    const detail = {
      sale: { id: 'sale1', total: 25 },
      fiscal: { voucherType: 8, status: 'Authorized' },
      creditNote: { returnId: 'return-nc', number: 26 },
      branch: 'Alta Córdoba',
      terminal: 'Caja 1',
      cashier: 'demo',
    };
    request.flush(detail);
    await vi.waitFor(() => expect(preview).toHaveBeenCalledExactlyOnceWith(detail));
    http.expectNone((r) => r.method === 'POST');
  });
  it('keeps an electronic refund pending until the provider confirms that refund', () => {
    const record = {
      id: 'return1',
      number: 1,
      saleId: 'sale1',
      total: 25,
      reason: 'Devolución de prueba',
      createdAtUtc: '2026-12-07T12:00:00Z',
      completedAtUtc: null,
      canceledAtUtc: null,
      accountAmount: 0,
      customer: 'Ana DEMO',
      fiscalRequired: false,
      fiscalStatus: 'NotRequired',
      fiscal: null,
      lines: [
        {
          id: 'rl1',
          saleLineId: 'line1',
          name: 'Asado',
          quantity: 0.5,
          restock: false,
          total: 25,
          taxableBase: 0,
          taxAmount: 0,
        },
      ],
      refunds: [
        {
          id: 'refund1',
          salePaymentId: 'pay1',
          method: 'mercadoPago',
          amount: 25,
          status: 'Pending',
          reference: null,
          confirmedAtUtc: null,
        },
      ],
    };
    const { fixture, http, page } = open([record]);
    page.querySelector<HTMLButtonElement>('.return-recent-option')!.click();
    http.expectOne('/api/pos/returns/return1').flush(record);
    fixture.detectChanges();
    const refundButton = Array.from(page.querySelectorAll('button')).find((b) =>
      b.textContent?.includes('Solicitar reintegro'),
    )!;
    refundButton.click();
    http
      .expectOne('/api/pos/returns/return1/refunds/refund1')
      .flush({ ...record, refunds: [{ ...record.refunds[0], status: 'Processing' }] });
    fixture.detectChanges();
    expect(page.querySelector<HTMLButtonElement>('.return-complete-button')!.disabled).toBe(true);
    expect(page.textContent).toContain('Consultar reintegro');
    http.expectNone('/api/pos/returns/return1/complete');
    Array.from(page.querySelectorAll('button'))
      .find((b) => b.textContent?.includes('Consultar reintegro'))!
      .click();
    http.expectOne('/api/pos/returns/return1/refunds/refund1').flush({
      ...record,
      refunds: [{ ...record.refunds[0], status: 'Completed', reference: 'Mercado Pago · REF1' }],
    });
    fixture.detectChanges();
    expect(page.querySelector<HTMLButtonElement>('.return-complete-button')!.disabled).toBe(false);
  });
});
