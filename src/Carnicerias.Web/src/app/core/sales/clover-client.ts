import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
export interface CloverContext { readonly draftId: string; readonly checkoutId: string; readonly instrumentId: string; }
export interface CloverChallenge { readonly id: string; readonly kind: 'signature' | 'payment'; readonly types: readonly string[]; readonly signature: { readonly width: number; readonly height: number; readonly paths: readonly string[] } | null; }
export interface CloverIntent { readonly paymentMode?: 'card' | 'qr'; readonly id: string; readonly amount: number; readonly status: 'Submitted' | 'Pending' | 'Approved' | 'Rejected' | 'NeedsReconciliation'; readonly approved: boolean; readonly lastReason: string; readonly providerPaymentId: string | null; readonly challenge: CloverChallenge | null; }
@Injectable({ providedIn: 'root' })
export class CloverClient {
 private readonly http = inject(HttpClient);
 private url(c: CloverContext) { return '/api/sales/drafts/'+c.draftId+'/checkout/'+c.checkoutId+'/instruments/'+c.instrumentId+'/clover'; }
 current(c: CloverContext) { return this.http.get<CloverIntent | null>(this.url(c), { withCredentials: true }); }
 execute(c: CloverContext, action: 'start' | 'qr' | 'check' | 'cancel' | 'decision', decision?: { readonly challengeId: string; readonly accept: boolean }) {
  return this.http.post<CloverIntent>(this.url(c)+(action==='start'?'':'/'+action), decision ?? null, { withCredentials: true });
 }
}
