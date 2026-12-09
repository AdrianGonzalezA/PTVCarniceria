import { TestBed } from '@angular/core/testing';
import { BrowserReceiptClient } from './browser-receipt-client';
import { ReceiptPdfClient, StoredReceiptDocument } from './receipt-pdf-client';
const detail = {
  sale: { id: 'sale1' },
  branch: 'Alta Córdoba',
  terminal: 'Caja 1',
  cashier: 'demo',
  fiscal: null,
} as StoredReceiptDocument;
describe('Receipt portal fallback', () => {
  let browser: {
    preview: ReturnType<typeof vi.fn>;
    print: ReturnType<typeof vi.fn>;
    save: ReturnType<typeof vi.fn>;
  };
  beforeEach(() => {
    Reflect.deleteProperty(window, 'carnicerias');
    browser = {
      preview: vi.fn().mockResolvedValue(undefined),
      print: vi.fn().mockResolvedValue(undefined),
      save: vi.fn().mockResolvedValue('comprobante-copia.pdf'),
    };
    TestBed.configureTestingModule({
      providers: [{ provide: BrowserReceiptClient, useValue: browser }],
    });
  });
  afterEach(() => Reflect.deleteProperty(window, 'carnicerias'));
  it('opens previews and printing in the portal when the native bridge is absent', async () => {
    const client = TestBed.inject(ReceiptPdfClient);
    await client.previewStored(detail);
    expect(browser.preview).toHaveBeenCalledExactlyOnceWith(detail);
    expect(await client.printStored(detail)).toEqual({ status: 'dialogOpened' });
    expect(browser.print).toHaveBeenCalledExactlyOnceWith(detail);
    expect(await client.saveStored(detail)).toBe('comprobante-copia.pdf');
    expect(browser.save).toHaveBeenCalledExactlyOnceWith(detail);
  });
  it('keeps the native output when Administration runs within Electron', async () => {
    const native = {
      previewReceipt: vi.fn().mockResolvedValue(undefined),
      printReceiptCopy: vi.fn().mockResolvedValue({ status: 'submitted' }),
      saveReceiptPdf: vi.fn().mockResolvedValue({ path: 'native.pdf' }),
    };
    Object.defineProperty(window, 'carnicerias', { value: native, configurable: true });
    const client = TestBed.inject(ReceiptPdfClient);
    await client.previewStored(detail);
    expect(native.previewReceipt).toHaveBeenCalledOnce();
    expect(await client.printStored(detail)).toEqual({ status: 'submitted' });
    expect(await client.saveStored(detail)).toBe('native.pdf');
    expect(browser.preview).not.toHaveBeenCalled();
    expect(browser.print).not.toHaveBeenCalled();
    expect(browser.save).not.toHaveBeenCalled();
  });
});
