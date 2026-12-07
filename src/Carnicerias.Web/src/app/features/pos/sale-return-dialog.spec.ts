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
