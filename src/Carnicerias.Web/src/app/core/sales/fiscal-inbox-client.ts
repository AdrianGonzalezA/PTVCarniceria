import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { AuthorizedFiscalDocument } from './fiscal-document-client';
import { StoredReceiptDocument } from './receipt-pdf-client';

export interface FiscalTask {
  readonly saleId: string;
  readonly date: string;
  readonly total: number;
  readonly recipient: string;
  readonly document: string | null;
  readonly status: AuthorizedFiscalDocument['status'];
}
export interface FiscalInboxPage {
  readonly pendingCount: number;
  readonly totalItems: number;
  readonly page: number;
  readonly pageSize: number;
  readonly items: readonly FiscalTask[];
}
@Injectable({providedIn:'root'})
export class FiscalInboxClient {
  private readonly http = inject(HttpClient);
  list(resolved = false, page = 1) {
    return this.http.get<FiscalInboxPage>('/api/fiscal-inbox', {
      params:{resolved, page}, withCredentials:true,
    });
  }
  document(saleId: string) {
    return this.http.get<StoredReceiptDocument>(
      '/api/sales/'+encodeURIComponent(saleId)+'/fiscal-inbox-document', {withCredentials:true});
  }
}
