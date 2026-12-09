import { inject, Injectable } from '@angular/core';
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
  previewStored(detail: StoredReceiptDocument, copy = true): Promise<void> {
    const bridge = (window as Window & { carnicerias?: ReceiptBridge }).carnicerias;
    if (!bridge?.previewReceipt)
      return Promise.reject(
        new Error('Esta acción requiere abrir Administración desde la aplicación POS actualizada.'),
      );
    return bridge.previewReceipt(this.storedPayload(detail, copy));
  }
  printStored(
    detail: StoredReceiptDocument,
  ): Promise<{ readonly status: 'submitted' | 'canceled' }> {
    const bridge = (window as Window & { carnicerias?: ReceiptBridge }).carnicerias;
    if (!bridge?.printReceiptCopy)
      return Promise.reject(
        new Error('Para reimprimir, abrí Administración desde la aplicación POS actualizada.'),
      );
    return bridge.printReceiptCopy(this.storedPayload(detail, true));
  }
  saveStored(detail: StoredReceiptDocument): Promise<string> {
    const bridge = (window as Window & { carnicerias?: ReceiptBridge }).carnicerias;
    if (!bridge?.saveReceiptPdf)
      return Promise.reject(
        new Error(
          'Para guardar la copia, abrí Administración desde la aplicación POS actualizada.',
        ),
      );
    return bridge.saveReceiptPdf(this.storedPayload(detail, true)).then((result) => result.path);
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
