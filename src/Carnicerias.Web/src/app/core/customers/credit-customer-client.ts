import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';

export interface CreditCustomerOption {
  readonly id: string;
  readonly code: string;
  readonly name: string;
}

export interface FiscalCustomerOption extends CreditCustomerOption {
  readonly fiscalTaxStatus: 'finalConsumer' | 'registered' | 'smallTaxpayer' | 'exempt' | null;
  readonly fiscalDocumentNumber: string | null;
  readonly fiscalAddress: string | null;
  readonly fiscalLocality: string | null;
  readonly fiscalProvince: string | null;
  readonly email?:string|null;readonly phone?:string|null;readonly fiscalDocumentType?:string|null;readonly fiscalPostalCode?:string|null;
  readonly profileUpdatedAtUtc?:string|null;readonly arcaUpdatedAtUtc?:string|null;
}

export interface FiscalLookupResult {
  readonly source: 'local' | 'arca' | 'manual';
  readonly customerId: string | null;
  readonly customerCode: string | null;
  readonly name: string | null;
  readonly documentNumber: string;
  readonly address: string | null;
  readonly locality: string | null;
  readonly province: string | null;
  readonly taxStatus: FiscalCustomerOption['fiscalTaxStatus'] | null;
  readonly notice: string | null;
  readonly profileUpdatedFromArca?:boolean;
  readonly email?:string|null;readonly phone?:string|null;readonly documentType?:string|null;readonly postalCode?:string|null;
  readonly profileUpdatedAtUtc?:string|null;readonly arcaUpdatedAtUtc?:string|null;
}

export interface CreditCustomerAccount {
  readonly customerId: string;
  readonly customerCode: string;
  readonly customerName: string;
  readonly isActive: boolean;
  readonly creditEnabled: boolean;
  readonly totalDebt: number;
  readonly creditAvailable: number;
  readonly saleCount: number;
  readonly page: number;
  readonly sales: readonly { readonly saleId: string; readonly chargedAtUtc: string;
    readonly originalAmount: number; readonly outstandingAmount: number }[];
}

export interface CustomerCollectionReceipt {
  readonly id: string;
  readonly receiptNumber: number;
  readonly customerId: string;
  readonly amount: number;
  readonly creditAmount: number;
  readonly method: string;
  readonly payments: readonly { readonly method: string; readonly tenderedAmount: number;
    readonly appliedAmount: number }[];
  readonly changeAmount: number;
  readonly createdAtUtc: string;
  readonly allocations: readonly { readonly saleId: string; readonly amount: number }[];
}

export interface CustomerCollectionRequest {
  readonly operationId: string;
  readonly method?: string;
  readonly amount: number;
  readonly allocations?: readonly { readonly saleId: string; readonly amount: number }[];
  readonly payments?: readonly { readonly method: string; readonly amount: number }[];
  readonly mercadoPagoIntentId?: string;
}

@Injectable({ providedIn: 'root' })
export class CreditCustomerClient {
  private readonly http = inject(HttpClient);

  search(search = '') {
    let params = new HttpParams();
    if (search) params = params.set('search', search);
    return this.http.get<readonly CreditCustomerOption[]>('/api/customers/credit-options',
      { params, withCredentials: true });
  }

  searchAccounts(search = '') {
    let params = new HttpParams();
    if (search) params = params.set('search', search);
    return this.http.get<readonly CreditCustomerOption[]>('/api/customers/account-options',
      { params, withCredentials: true });
  }

  searchFiscal(search = '') {
    let params = new HttpParams();
    if (search) params = params.set('search', search);
    return this.http.get<readonly FiscalCustomerOption[]>('/api/customers/fiscal-options',
      { params, withCredentials: true });
  }

  lookupFiscal(cuit: string) {
    return this.http.post<FiscalLookupResult>('/api/customers/fiscal-lookup',null,
      { params: new HttpParams().set('cuit', cuit), withCredentials: true });
  }


  saveFiscal(request:{customerId?:string|null;name:string;fiscalTaxStatus:string;documentNumber?:string|null;
    address?:string|null;locality?:string|null;province?:string|null;email?:string|null;phone?:string|null;
    documentType?:string|null;postalCode?:string|null;expectedUpdatedAtUtc?:string|null;emailCopyRequested?:boolean}){
    return this.http.post<FiscalCustomerOption>('/api/customers/fiscal-profile',request,{withCredentials:true});
  }

  account(customerId: string, page = 1) {
    return this.http.get<CreditCustomerAccount>(`/api/customers/${encodeURIComponent(customerId)}/account`,
      { params: new HttpParams().set('page', page), withCredentials: true });
  }


  collect(customerId: string, request: CustomerCollectionRequest) {
    return this.http.post<CustomerCollectionReceipt>(
      `/api/customers/${encodeURIComponent(customerId)}/collections`, request,
      { withCredentials: true });
  }

  findCollection(operationId: string) {
    return this.http.get<CustomerCollectionReceipt | null>(
      `/api/customers/collections/operations/${encodeURIComponent(operationId)}`,
      { withCredentials: true });
  }
}
