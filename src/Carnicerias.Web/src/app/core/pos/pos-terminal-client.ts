import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { tap } from 'rxjs';
import { CompanyBranding,CompanyBrandingStore } from '../company/company-branding-store';

export interface PosTerminal {
  readonly id: string;
  readonly name: string;
  readonly companyId: string;
  readonly companyName: string;
  readonly branding?: CompanyBranding|null;
  readonly branchId: string;
  readonly branchName: string;
}

@Injectable({ providedIn: 'root' })
export class PosTerminalClient {
  private readonly http = inject(HttpClient);
  private readonly branding = inject(CompanyBrandingStore);

  current() {
    return this.http.get<PosTerminal>('/api/pos-terminals/current', { withCredentials: true })
      .pipe(tap({next: terminal => this.branding.applyTerminal(terminal.branding),error: () => this.branding.applyTerminal(null)}));
  }
}
