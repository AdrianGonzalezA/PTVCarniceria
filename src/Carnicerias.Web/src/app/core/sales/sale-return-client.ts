import type { StoredReceiptDocument } from './receipt-pdf-client';
import type { CreditNoteReceipt } from './receipt-pdf-client';
import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';

export interface ReturnSaleSummary {
  id: string;
  date: string;
  total: number;
  customer: string;
  document?: string | null;
  receipt: string;
  fiscal: boolean;
}
export interface ReturnSaleLine {
  id: string;
  code: string;
  name: string;
  unit: string;
  quantity: number;
  unitPrice: number;
  total: number;
  returnedQuantity: number;
  returnedAmount: number;
  availableQuantity: number;
  unitSale: boolean;
  trackedPiece: boolean;
}
export interface ReturnSalePayment {
  id: string;
  method: string;
  amount: number;
  available: number;
}
export interface ReturnSale {
  id: string;
  total: number;
  date: string;
  customer: string;
  document?: string | null;
  receipt: string;
  fiscalRequired: boolean;
  originalAuthorized: boolean;
  accountAvailable: number;
  lines: ReturnSaleLine[];
  payments: ReturnSalePayment[];
}
export interface ReturnLineChoice {
  saleLineId: string;
  quantity: number;
  restock: boolean;
}
export interface ReturnPreview {
  total: number;
  lines: {
    saleLineId: string;
    quantity: number;
    restock: boolean;
    total: number;
    taxableBase: number;
    taxAmount: number;
  }[];
}
export interface ReturnCreateRequest {
  operationId: string;
  saleId: string;
  reason: string;
  expectedTotal: number;
  lines: ReturnLineChoice[];
  refunds: { salePaymentId: string; amount: number }[];
  accountAmount: number;
}
export interface RecentSaleReturn {
  id: string;
  number: number;
  saleId: string;
  total: number;
  reason: string;
  createdAtUtc: string;
  completedAtUtc: string | null;
  canceledAtUtc: string | null;
}
export interface SaleReturnRecord extends RecentSaleReturn {
  accountAmount: number;
  customer: string;
  fiscalRequired: boolean;
  fiscalStatus: string;
  fiscal: null | {
    id: string;
    pointOfSale: number;
    voucherType: number;
    number: number;
    issueDate: string;
    cae: string | null;
    caeExpiry: string | null;
    errorCodes: string | null;
  };
  lines: {
    id: string;
    saleLineId: string;
    name: string;
    quantity: number;
    restock: boolean;
    total: number;
    taxableBase: number;
    taxAmount: number;
  }[];
  refunds: {
    id: string;
    salePaymentId: string;
    method: string;
    amount: number;
    status: string;
    reference: string | null;
    confirmedAtUtc: string | null;
  }[];
}
@Injectable({ providedIn: 'root' })
export class SaleReturnClient {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/pos/returns';
  sales(search = '', from = '', to = '') {
    let params = new HttpParams();
    if (search.trim()) params = params.set('search', search.trim());
    if (from) params = params.set('from', from);
    if (to) params = params.set('to', to);
    return this.http.get<ReturnSaleSummary[]>(this.url + '/sales', {
      params,
      withCredentials: true,
    });
  }
  sale(id: string) {
    return this.http.get<ReturnSale>(this.url + '/sales/' + encodeURIComponent(id), {
      withCredentials: true,
    });
  }
  recent(saleId?: string, skip = 0) {
    let params = new HttpParams();
    if (saleId) params = params.set('saleId', saleId);
    if (skip) params = params.set('skip', skip);
    return this.http.get<RecentSaleReturn[]>(this.url, { params, withCredentials: true });
  }
  get(id: string) {
    return this.http.get<SaleReturnRecord>(this.url + '/' + encodeURIComponent(id), {
      withCredentials: true,
    });
  }
  internalNoteReceipt(id: string) {
    return this.http.get<StoredReceiptDocument>(this.url + '/' + encodeURIComponent(id) + '/internal-note-receipt', {withCredentials:true});
  }
  creditNoteReceipt(id: string) {
    return this.http.get<CreditNoteReceipt>(
      this.url + '/' + encodeURIComponent(id) + '/credit-note-receipt',
      { withCredentials: true },
    );
  }
  preview(saleId: string, lines: ReturnLineChoice[]) {
    return this.http.post<ReturnPreview>(
      this.url + '/preview',
      { saleId, lines },
      { withCredentials: true },
    );
  }
  create(request: ReturnCreateRequest) {
    return this.http.post<SaleReturnRecord>(this.url, request, { withCredentials: true });
  }
  action(id: string, action: 'credit-note' | 'complete' | 'cancel') {
    return this.http.post<SaleReturnRecord>(
      this.url + '/' + encodeURIComponent(id) + '/' + action,
      {},
      { withCredentials: true },
    );
  }
  refund(id: string, refundId: string, confirmDelivered = false, reference: string | null = null) {
    return this.http.post<SaleReturnRecord>(
      this.url + '/' + encodeURIComponent(id) + '/refunds/' + encodeURIComponent(refundId),
      { confirmDelivered, reference },
      { withCredentials: true },
    );
  }
}
