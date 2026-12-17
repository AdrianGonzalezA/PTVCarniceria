import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';

export interface CloverSettings {
  readonly provider: 'clover';
  readonly environment: 'sandbox';
  readonly clientId: string;
  readonly merchantId: string;
  readonly hasClientSecret: boolean;
  readonly isConnected: boolean;
  readonly requiresReauthorization: boolean;
  readonly accessTokenExpiresAtUtc: string | null;
  readonly refreshTokenExpiresAtUtc: string | null;
}

export interface CloverAuthorization {
  readonly authorizeUrl: string;
  readonly expiresAtUtc: string;
}

export interface CloverDevice {
  readonly id: string;
  readonly name: string;
  readonly model: string;
}

export interface CloverRegister {
  readonly id: string;
  readonly name: string;
  readonly branchName: string;
  readonly isActive: boolean;
  readonly deviceId: string | null;
  readonly remoteApplicationId: string | null;
  readonly identityMatches: boolean;
}

@Injectable({ providedIn: 'root' })
export class AdminCloverClient {
  private readonly http = inject(HttpClient);
  private readonly endpoint = '/api/admin/payment-gateways/clover';

  get() {
    return this.http.get<CloverSettings>(this.endpoint, { withCredentials: true });
  }

  save(clientId: string, merchantId: string, clientSecret: string) {
    return this.http.put<Pick<CloverSettings, 'clientId' | 'merchantId' | 'hasClientSecret' | 'isConnected'>>(
      this.endpoint, { clientId, merchantId, clientSecret: clientSecret || null },
      { withCredentials: true });
  }

  authorize() {
    return this.http.post<CloverAuthorization>(`${this.endpoint}/authorization`, null,
      { withCredentials: true });
  }

  checkConnection() {
    return this.http.post<{ readonly status: 'verified'; readonly environment: 'sandbox' }>(
      `${this.endpoint}/connection`, null, { withCredentials: true });
  }

  registers() {
    return this.http.get<{ readonly registers: readonly CloverRegister[]; readonly paymentsEnabled: boolean }>(
      this.endpoint + '/registers', { withCredentials: true });
  }

  saveRegister(id: string, remoteApplicationId: string, deviceId: string) {
    return this.http.put(this.endpoint + '/registers/' + id, { remoteApplicationId, deviceId },
      { withCredentials: true });
  }

  removeRegister(id: string) {
    return this.http.delete(this.endpoint + '/registers/' + id, { withCredentials: true });
  }

  listDevices() {
    return this.http.post<{ readonly environment: 'sandbox'; readonly devices: readonly CloverDevice[] }>(
      `${this.endpoint}/devices`, null, { withCredentials: true });
  }
}
