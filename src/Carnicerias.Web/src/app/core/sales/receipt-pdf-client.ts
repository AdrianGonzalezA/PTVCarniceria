import {BrowserReceiptClient} from './browser-receipt-client';
import { inject, Injectable, Injector } from '@angular/core';
import { CompanyBranding, CompanyBrandingStore } from '../company/company-branding-store';
import { ConfirmedSale } from './sale-draft-client';
import { AuthorizedFiscalDocument } from './fiscal-document-client';

export interface CreditNoteDetails {
  readonly returnId: string;
  readonly number: number;
  readonly reason: string;
  readonly originalVoucherType: 1 | 6;
  readonly originalPointOfSale: number;
  readonly originalNumber: number;
  readonly originalIssueDate: string;
}
export interface StoredReceiptDocument {
  readonly copyScope?: 'fiscalInbox' | 'posReturn';
  readonly internalNote?: { readonly returnId: string; readonly number: number; readonly reason: string };
  readonly sale: ConfirmedSale;
  readonly fiscal: AuthorizedFiscalDocument | null;
  readonly creditNote?: CreditNoteDetails;
  readonly branch: string;
  readonly terminal: string;
  readonly cashier: string;
}
export interface CreditNoteReceipt extends StoredReceiptDocument {
  readonly sale: ConfirmedSale;
  readonly fiscal: AuthorizedFiscalDocument;
  readonly creditNote: CreditNoteDetails;
  readonly branch: string;
  readonly terminal: string;
  readonly cashier: string;
}

export type ReceiptPayload = Omit<ConfirmedSale, 'id'> & {
  readonly copy?: boolean;
  readonly creditNote?: CreditNoteDetails;
  readonly saleId: string;
  readonly branch: string;
  readonly terminal: string;
  readonly cashier: string;
  readonly fiscal?: AuthorizedFiscalDocument;
  readonly companyBranding?: CompanyBranding;
};

interface ReceiptBridge {
  printReceiptCopy?(
    request: ReceiptPayload,
  ): Promise<{ readonly status: 'submitted' | 'canceled' }>;
  previewReceipt(request: ReceiptPayload): Promise<void>;
  saveReceiptPdf(request: ReceiptPayload): Promise<{ readonly path: string }>;
}

export function receiptPayload(
  sale: ConfirmedSale,
  branch: string,
  terminal: string,
  cashier: string,
  fiscal?: AuthorizedFiscalDocument,
  companyBranding?: CompanyBranding | null,
): ReceiptPayload {
  const { id, ...detail } = sale;
  return {
    ...detail,
    saleId: id,
    branch,
    terminal,
    cashier,
    ...(fiscal ? { fiscal } : {}),
    ...(companyBranding ? { companyBranding } : {}),
  };
}

@Injectable({ providedIn: 'root' })
export class ReceiptPdfClient {
  private readonly injector=inject(Injector);
  private get browser():BrowserReceiptClient{return this.injector.get(BrowserReceiptClient);}
  private readonly branding = inject(CompanyBrandingStore);
  preview(
    sale: ConfirmedSale,
    branch: string,
    terminal: string,
    cashier: string,
    fiscal?: AuthorizedFiscalDocument,
  ): Promise<void> {
    const bridge = (window as Window & { carnicerias?: ReceiptBridge }).carnicerias;
    if (!bridge?.previewReceipt)
      return Promise.reject(new Error('La vista previa requiere la versión actualizada del POS.'));
    return bridge.previewReceipt(
      receiptPayload(sale, branch, terminal, cashier, fiscal, this.branding.current()),
    );
  }
  previewCreditNote(detail: CreditNoteReceipt): Promise<void> {
    return this.previewStored(detail, false);
  }
  previewStored(detail: StoredReceiptDocument, copy = true, canOpen?: () => boolean): Promise<void> {
    if (canOpen && !canOpen()) return Promise.resolve();
    const bridge = (window as Window & { carnicerias?: ReceiptBridge }).carnicerias;
    if(bridge?.previewReceipt && !detail.internalNote)return bridge.previewReceipt(this.storedPayload(detail,copy));
    return canOpen ? this.browser.preview(detail,canOpen) : this.browser.preview(detail);
  }
  printStored(detail: StoredReceiptDocument): Promise<{readonly status:'submitted'|'canceled'|'dialogOpened'}> {
    const bridge = (window as Window & { carnicerias?: ReceiptBridge }).carnicerias;
    return bridge?.printReceiptCopy && !detail.internalNote ? bridge.printReceiptCopy(this.storedPayload(detail,true)) : this.browser.print(detail).then(()=>({status:'dialogOpened'}));
  }
  saveStored(detail: StoredReceiptDocument): Promise<string> {
    const bridge = (window as Window & { carnicerias?: ReceiptBridge }).carnicerias;
    return bridge?.saveReceiptPdf && !detail.internalNote ? bridge.saveReceiptPdf(this.storedPayload(detail,true)).then(result=>result.path) : this.browser.save(detail);
  }
  private storedPayload(detail: StoredReceiptDocument, copy: boolean): ReceiptPayload {
    return {
      ...receiptPayload(
        detail.sale,
        detail.branch,
        detail.terminal,
        detail.cashier,
        detail.fiscal ?? undefined,
        this.branding.current(),
      ),
      ...(detail.creditNote ? { creditNote: detail.creditNote } : {}),
      copy,
    };
  }
  save(
    sale: ConfirmedSale,
    branch: string,
    terminal: string,
    cashier: string,
    fiscal?: AuthorizedFiscalDocument,
  ): Promise<string> {
    const bridge = (window as Window & { carnicerias?: ReceiptBridge }).carnicerias;
    if (!bridge)
      return Promise.reject(new Error('La impresión virtual solo está disponible en Electron.'));
    return bridge
      .saveReceiptPdf(
        receiptPayload(sale, branch, terminal, cashier, fiscal, this.branding.current()),
      )
      .then(({ path }) => path);
  }
}
