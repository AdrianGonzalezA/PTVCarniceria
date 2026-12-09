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
export interface CreditNoteReceipt {
  readonly sale: ConfirmedSale;
  readonly fiscal: AuthorizedFiscalDocument;
  readonly creditNote: CreditNoteDetails;
  readonly branch: string;
  readonly terminal: string;
  readonly cashier: string;
}

export type ReceiptPayload = Omit<ConfirmedSale, 'id'> & {
  readonly creditNote?: CreditNoteDetails;
  readonly saleId: string;
  readonly branch: string;
  readonly terminal: string;
  readonly cashier: string;
  readonly fiscal?: AuthorizedFiscalDocument;
  readonly companyBranding?: CompanyBranding;
};

interface ReceiptBridge {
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
    const bridge = (window as Window & { carnicerias?: ReceiptBridge }).carnicerias;
    if (!bridge?.previewReceipt)
      return Promise.reject(new Error('La vista previa requiere la versión actualizada del POS.'));
    return bridge.previewReceipt({
      ...receiptPayload(
        detail.sale,
        detail.branch,
        detail.terminal,
        detail.cashier,
        detail.fiscal,
        this.branding.current(),
      ),
      creditNote: detail.creditNote,
    });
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
