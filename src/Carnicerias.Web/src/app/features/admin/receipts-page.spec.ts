import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { ReceiptsPage } from './receipts-page';
import { ReceiptPdfClient } from '../../core/sales/receipt-pdf-client';
const invoice = {
  id: 'doc1',
  sourceId: 'sale1',
  saleId: 'sale1',
  kind: 'electronicInvoice',
  date: '2026-12-09T10:00:00Z',
  branchId: 'branch1',
  branchName: 'Alta Córdoba',
  customer: 'Ana Demo',
  document: '20164755100',
  total: 121,
  pointOfSale: 99,
  number: 30,
  voucherType: 6,
  canReprint: true,
  status: 'authorized',
};
describe('ReceiptsPage', () => {
  let preview: ReturnType<typeof vi.fn>,
    print: ReturnType<typeof vi.fn>,
    save: ReturnType<typeof vi.fn>;
  beforeEach(() => {
    preview = vi.fn().mockResolvedValue(undefined);
    print = vi.fn().mockResolvedValue({ status: 'submitted' });
    save = vi.fn().mockResolvedValue('local.pdf');
    TestBed.configureTestingModule({
      imports: [ReceiptsPage],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: ReceiptPdfClient,
          useValue: { previewStored: preview, printStored: print, saveStored: save },
        },
      ],
    });
  });
  afterEach(() => TestBed.inject(HttpTestingController).verify());
  function open(items: unknown[] = [invoice], totalItems = items.length) {
    const fixture = TestBed.createComponent(ReceiptsPage);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/sessions/current').flush({
      username: 'admin',
      context: {
        companyId: 'company1',
        companyName: 'La Rústica',
        branchId: 'branch1',
        branchName: 'Alta Córdoba',
        permissions: ['organization.manage'],
      },
    });
    http
      .expectOne('/api/admin/companies/company1/branches')
      .flush([{ id: 'branch1', name: 'Alta Córdoba', isActive: true }]);
    const query = http.expectOne((r) => r.url === '/api/admin/receipts');
    expect(query.request.params.get('page')).toBe('1');
    query.flush({ items, page: 1, pageSize: 30, totalItems });
    fixture.detectChanges();
    return { fixture, http, page: fixture.nativeElement as HTMLElement };
  }
  it('shows stored document identity and blocks fiscal receipts without authorization', () => {
    const { page, http } = open([
      invoice,
      {
        ...invoice,
        id: 'pending',
        sourceId: 'sale2',
        saleId: '781969a9-1111-2222-3333-444444444444',
        number: null,
        canReprint: false,
        status: 'notAuthorized',
      },
    ]);
    expect(page.textContent).toContain('00099-00000030');
    expect(page.textContent).toContain('Ana Demo');
    const pending = page.querySelectorAll('tbody tr')[1];
    expect(Array.from(pending.querySelectorAll('button')).every((b) => b.disabled)).toBe(true);
    expect(pending.textContent).toContain('Venta sin autorización fiscal');
    expect(page.textContent).not.toContain('781969a9');
    http.expectNone((r) => r.method !== 'GET');
  });
  it('identifies non-fiscal credit notes and opens their saved return document', async () => {
    const note={...invoice,id:'return53',sourceId:'return53',kind:'creditNote',status:'internalNote',pointOfSale:null,number:null,voucherType:null,returnNumber:53};
    const {fixture,http,page}=open([note]);
    expect(page.textContent).toContain('Nota de crédito no fiscal');
    page.querySelector<HTMLButtonElement>('.receipt-preview')!.click();
    const request=http.expectOne('/api/admin/receipts/returns/return53/document');
    request.flush({sale:{id:'sale1'},fiscal:null,internalNote:{returnId:'return53',number:53,reason:'Devolución'},branch:'Alta Córdoba',terminal:'Caja 1',cashier:'demo'});
    await vi.waitFor(()=>expect(preview).toHaveBeenCalledOnce());fixture.detectChanges();
    http.expectNone(r=>r.method!=='GET');
  });
  it('uses read-only document queries for preview, printing and PDF copies', async () => {
    const { fixture, http, page } = open();
    const detail = {
      sale: { id: 'sale1', total: 121 },
      fiscal: { status: 'Authorized', number: 30 },
      branch: 'Alta Córdoba',
      terminal: 'Caja 1',
      cashier: 'demo',
    };
    for (const [css, method] of [
      ['.receipt-preview', preview],
      ['.receipt-print', print],
      ['.receipt-save', save],
    ] as const) {
      page.querySelector<HTMLButtonElement>(css)!.click();
      const request = http.expectOne('/api/admin/receipts/sales/sale1/document');
      expect(request.request.method).toBe('GET');
      request.flush(detail);
      await vi.waitFor(() => {
        fixture.detectChanges();
        expect(method).toHaveBeenCalledExactlyOnceWith(detail);
        expect(page.querySelector<HTMLButtonElement>(css)!.disabled).toBe(false);
      });
    }
    expect(page.textContent).toContain('descargada');
    http.expectNone((r) => r.method !== 'GET');
  });
  it('opens a credit note from its stored return document without issuing it', async () => {
    const { fixture, http, page } = open([
      {
        ...invoice,
        id: 'nc1',
        kind: 'creditNote',
        sourceId: 'return52',
        number: 2,
        voucherType: 8,
      },
    ]);
    page.querySelector<HTMLButtonElement>('.receipt-preview')!.click();
    const request = http.expectOne('/api/admin/receipts/returns/return52/document');
    const detail = {
      sale: { id: 'sale1' },
      fiscal: { voucherType: 8 },
      creditNote: { returnId: 'return52' },
    };
    request.flush(detail);
    await vi.waitFor(() => expect(preview).toHaveBeenCalledExactlyOnceWith(detail));
    http.expectNone((r) => r.method !== 'GET');
    fixture.destroy();
  });
  it('applies document searches and keeps pagination on the server', () => {
    const { fixture, http, page } = open([invoice], 31);
    const input = page.querySelector<HTMLInputElement>('#receipt-search')!;
    input.value = '00099-00000030';
    input.dispatchEvent(new Event('input', { bubbles: true }));
    page
      .querySelector('form')!
      .dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
    const query = http.expectOne((r) => r.url === '/api/admin/receipts');
    expect(query.request.params.get('search')).toBe('00099-00000030');
    expect(query.request.params.get('page')).toBe('1');
    query.flush({ items: [invoice], page: 1, pageSize: 30, totalItems: 31 });
    fixture.detectChanges();
    page.querySelector<HTMLButtonElement>('.receipt-next')!.click();
    const next = http.expectOne((r) => r.url === '/api/admin/receipts');
    expect(next.request.params.get('page')).toBe('2');
    next.flush({ items: [], page: 2, pageSize: 30, totalItems: 31 });
  });
  it('selects a suggested document and clears it when filters are applied again',async()=>{const {fixture,http,page}=open();const input=page.querySelector<HTMLInputElement>('#receipt-search')!;input.value='Ana';input.dispatchEvent(new Event('input',{bubbles:true}));await new Promise(resolve=>setTimeout(resolve,240));http.expectOne(r=>r.url==='/api/admin/receipts').flush({items:[invoice],page:1,pageSize:30,totalItems:1});fixture.detectChanges();expect(page.querySelector('[role="option"]')?.textContent).toContain('Ana Demo');expect(page.querySelector('[role="option"]')?.textContent).toContain('20164755100');input.dispatchEvent(new KeyboardEvent('keydown',{key:'ArrowDown',bubbles:true,cancelable:true}));input.dispatchEvent(new KeyboardEvent('keydown',{key:'Enter',bubbles:true,cancelable:true}));fixture.detectChanges();expect(input.value).toBe('00099-00000030');expect(page.querySelector('[aria-label="Comprobante seleccionado"]')).not.toBeNull();expect((page.querySelector('.table-wrap') as HTMLElement).style.display).toBe('none');page.querySelector('form')!.dispatchEvent(new Event('submit',{bubbles:true,cancelable:true}));http.expectOne(r=>r.url==='/api/admin/receipts').flush({items:[],page:1,pageSize:30,totalItems:0});fixture.detectChanges();expect(page.querySelector('[aria-label="Comprobante seleccionado"]')).toBeNull();fixture.destroy();});
 it('shows Argentine dates while submitting ISO dates and blocks impossible dates',()=>{const{fixture,http,page}=open();const from=page.querySelector<HTMLInputElement>('#receipt-from')!;const to=page.querySelector<HTMLInputElement>('#receipt-to')!;expect(from.type).toBe('text');for(const [input,date]of[[from,'09/12/2026'],[to,'10/12/2026']]as const){input.value=date;input.dispatchEvent(new Event('change',{bubbles:true}));}page.querySelector<HTMLButtonElement>('form button[type="submit"]')!.click();const request=http.expectOne(r=>r.url==='/api/admin/receipts');expect(request.request.params.get('from')).toBe('2026-12-09');expect(request.request.params.get('to')).toBe('2026-12-10');request.flush({items:[],page:1,pageSize:30,totalItems:0});fixture.detectChanges();from.value='31/02/2026';from.dispatchEvent(new Event('input',{bubbles:true}));page.querySelector<HTMLButtonElement>('form button[type="submit"]')!.click();http.expectNone(r=>r.url==='/api/admin/receipts');fixture.destroy();});

});
