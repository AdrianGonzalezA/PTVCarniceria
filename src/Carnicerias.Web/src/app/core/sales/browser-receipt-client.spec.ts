import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { BrowserReceiptClient } from './browser-receipt-client';
import type { StoredReceiptDocument } from './receipt-pdf-client';
const detail = {
  sale: { id: 'sale1' },
  branch: 'La Rústica',
  terminal: 'Caja 1',
  cashier: 'demo',
  fiscal: null,
} as StoredReceiptDocument;
describe('Browser receipt viewer', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    Object.defineProperty(HTMLDialogElement.prototype, 'showModal', {
      configurable: true,
      value: vi.fn(function (this: HTMLDialogElement) {
        this.setAttribute('open', '');
      }),
    });
    Object.defineProperty(HTMLDialogElement.prototype, 'close', {
      configurable: true,
      value: vi.fn(function (this: HTMLDialogElement) {
        this.removeAttribute('open');
        this.dispatchEvent(new Event('close'));
      }),
    });
  });
  afterEach(() => {
    document
      .querySelectorAll<HTMLDialogElement>('.browser-receipt-dialog')
      .forEach((dialog) => dialog.close());
    TestBed.inject(HttpTestingController).verify();
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
    Reflect.deleteProperty(HTMLDialogElement.prototype, 'showModal');
    Reflect.deleteProperty(HTMLDialogElement.prototype, 'close');
  });
  it('loads read-only HTML in a script-free viewer and opens the browser print dialog', async () => {
    const client = TestBed.inject(BrowserReceiptClient);
    const promise = client.print(detail);
    const request = TestBed.inject(HttpTestingController).expectOne(
      '/api/admin/receipts/sales/sale1/copy.html',
    );
    expect(request.request.method).toBe('GET');
    expect(request.request.withCredentials).toBe(true);
    request.flush('<!doctype html><h1>Copia guardada</h1>');
    await vi.waitFor(() =>
      expect(document.querySelector('.browser-receipt-dialog iframe')).not.toBeNull(),
    );
    const frame = document.querySelector<HTMLIFrameElement>('.browser-receipt-dialog iframe')!;
    expect(frame.srcdoc).toContain('Copia guardada');
    expect(frame.getAttribute('sandbox')).toBe('allow-same-origin allow-modals');
    const print = vi.fn();
    Object.defineProperty(frame, 'contentWindow', {
      value: { focus: vi.fn(), print },
      configurable: true,
    });
    frame.dispatchEvent(new Event('load'));
    await promise;
    expect(print).toHaveBeenCalledOnce();
    document.querySelector<HTMLDialogElement>('.browser-receipt-dialog')!.close();
    expect(document.querySelector('.browser-receipt-dialog')).toBeNull();
  });
  it('does not open HTML arriving after the requesting screen is closed', async () => {
    let allowed=true;
    const client=TestBed.inject(BrowserReceiptClient);
    const preview=client.preview.bind(client) as (detail:StoredReceiptDocument,canOpen:()=>boolean)=>Promise<void>;
    const promise=preview(detail,()=>allowed);
    const request=TestBed.inject(HttpTestingController).expectOne('/api/admin/receipts/sales/sale1/copy.html');
    allowed=false;request.flush('<!doctype html><h1>Copia tardía</h1>');
    await Promise.resolve();await Promise.resolve();
    const dialog=document.querySelector<HTMLDialogElement>('.browser-receipt-dialog');
    if(dialog) {dialog.querySelector('iframe')!.dispatchEvent(new Event('load'));}
    await promise;
    expect(document.querySelector('.browser-receipt-dialog')).toBeNull();
  });
  it('uses the cashier-scoped copy route for fiscal inbox documents', async () => {
    const create = vi.fn().mockReturnValue('blob:copy');
    vi.stubGlobal('URL', class extends URL { static override createObjectURL=create; static override revokeObjectURL=vi.fn(); });
    vi.spyOn(HTMLAnchorElement.prototype,'click').mockImplementation(()=>undefined);
    const promise=TestBed.inject(BrowserReceiptClient).save({...detail,copyScope:'fiscalInbox'} as StoredReceiptDocument);
    const request=TestBed.inject(HttpTestingController).expectOne('/api/sales/sale1/fiscal-inbox-copy.pdf');
    expect(request.request.withCredentials).toBe(true);
    request.flush(new Blob(['%PDF-1.7'],{type:'application/pdf'}));await promise;
  });
  it('downloads the protected PDF without a native bridge', async () => {
    const create = vi.fn().mockReturnValue('blob:copy');
    const revoke = vi.fn();
    vi.stubGlobal(
      'URL',
      class extends URL {
        static override createObjectURL = create;
        static override revokeObjectURL = revoke;
      },
    );
    vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);
    const promise = TestBed.inject(BrowserReceiptClient).save(detail);
    const request = TestBed.inject(HttpTestingController).expectOne(
      '/api/admin/receipts/sales/sale1/copy.pdf',
    );
    expect(request.request.method).toBe('GET');
    request.flush(new Blob(['%PDF-1.7'], { type: 'application/pdf' }));
    expect(await promise).toBe('comprobante-copia.pdf');
    expect(create).toHaveBeenCalledOnce();
  });
});
