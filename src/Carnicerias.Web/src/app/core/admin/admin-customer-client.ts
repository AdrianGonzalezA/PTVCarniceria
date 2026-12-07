import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';

export interface AdminCustomer {
  readonly id: string;
  readonly code: string;
  readonly name: string;
  readonly isActive: boolean;
  readonly creditEnabled: boolean;
  readonly fiscalTaxStatus?: 'finalConsumer' | 'registered' | 'smallTaxpayer' | 'exempt' | null;
  readonly fiscalDocumentNumber?: string | null;
  readonly fiscalAddress?: string | null;
  readonly fiscalLocality?: string | null;
  readonly fiscalProvince?: string | null;
  readonly email?:string|null;readonly phone?:string|null;readonly fiscalDocumentType?:string|null;readonly fiscalPostalCode?:string|null;
  readonly profileUpdatedAtUtc?:string|null;readonly arcaUpdatedAtUtc?:string|null;
}

export interface AdminCustomerFiscalProfile {
  readonly fiscalTaxStatus: NonNullable<AdminCustomer['fiscalTaxStatus']>;
  readonly fiscalDocumentNumber?: string;
  readonly fiscalAddress?: string;
  readonly fiscalLocality?: string;
  readonly fiscalProvince?: string;
}

export interface AdminCustomerPage {
  readonly items: readonly AdminCustomer[];
  readonly page: number;
  readonly pageSize: number;
  readonly totalItems: number;
  readonly totalPages: number;
}

export interface AdminCustomerUpdate {
  readonly code?: string;
  readonly name?: string;
  readonly isActive?: boolean;
  readonly creditEnabled?: boolean;
  readonly clearFiscalProfile?: boolean;
  readonly updateContact?:boolean;readonly email?:string|null;readonly phone?:string|null;
  readonly updateFiscalIdentity?:boolean;readonly fiscalDocumentType?:string|null;readonly fiscalPostalCode?:string|null;
  readonly fiscalTaxStatus?: AdminCustomerFiscalProfile['fiscalTaxStatus'];
  readonly fiscalDocumentNumber?: string;
  readonly fiscalAddress?: string;
  readonly fiscalLocality?: string;
  readonly fiscalProvince?: string;
}

@Injectable({ providedIn: 'root' })
export class AdminCustomerClient {
  private readonly http = inject(HttpClient);
  private readonly endpoint = '/api/admin/customers';

  list(page = 1, search = '') {
    let params = new HttpParams().set('page', page).set('pageSize', 20);
    if (search) params = params.set('search', search);
    return this.http.get<AdminCustomerPage>(this.endpoint, { params, withCredentials: true });
  }

  create(code: string, name: string, fiscal?: AdminCustomerFiscalProfile,contact?:Pick<AdminCustomer,'email'|'phone'|'fiscalDocumentType'|'fiscalPostalCode'>) {
    return this.http.post<AdminCustomer>(this.endpoint, { code, name, ...fiscal,...contact }, { withCredentials: true });
  }

  update(id: string, changes: AdminCustomerUpdate) {
    return this.http.patch<AdminCustomer>(`${this.endpoint}/${id}`, changes, { withCredentials: true });
  }
}
