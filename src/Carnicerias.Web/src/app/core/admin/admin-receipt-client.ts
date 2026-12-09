import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import type { StoredReceiptDocument } from '../sales/receipt-pdf-client';
export type ReceiptKind = 'nonFiscalTicket' | 'fiscalTicket' | 'electronicInvoice' | 'creditNote';
export interface AdminReceiptItem {
  readonly id: string;
  readonly sourceId: string;
  readonly saleId: string;
  readonly kind: ReceiptKind;
  readonly date: string;
  readonly branchId: string;
  readonly branchName: string;
  readonly customer: string;
  readonly document: string;
  readonly total: number;
  readonly pointOfSale: number | null;
  readonly number: number | null;
  readonly voucherType: number | null;
  readonly returnNumber: number | null;
  readonly canReprint: boolean;
  readonly status: string;
}
export interface AdminReceiptPage {
  readonly items: readonly AdminReceiptItem[];
  readonly page: number;
  readonly pageSize: number;
  readonly totalItems: number;
}
export interface ReceiptFilters {
  readonly search?: string;
  readonly kind?: ReceiptKind | '';
  readonly branchId?: string;
  readonly from?: string;
  readonly to?: string;
  readonly page: number;
}
@Injectable({ providedIn: 'root' })
export class AdminReceiptClient {
  private readonly http = inject(HttpClient);
  list(filters: ReceiptFilters) {
    let params = new HttpParams().set('page', filters.page);
    for (const key of ['search', 'kind', 'branchId', 'from', 'to'] as const) {
      const value = filters[key]?.trim();
      if (value) params = params.set(key, value);
    }
    return this.http.get<AdminReceiptPage>('/api/admin/receipts', {
      params,
      withCredentials: true,
    });
  }
  document(item: AdminReceiptItem) {
    return this.http.get<StoredReceiptDocument>(
      '/api/admin/receipts/' +
        (item.kind === 'creditNote' ? 'returns' : 'sales') +
        '/' +
        encodeURIComponent(item.sourceId) +
        '/document',
      { withCredentials: true },
    );
  }
}
