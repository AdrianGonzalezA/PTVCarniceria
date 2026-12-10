import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
export interface SaasOperatorSession { readonly operatorId:string; readonly username:string; readonly expiresAtUtc:string; }
export interface SaasTenant { readonly tenantId:string; readonly companyId:string; readonly code:string; readonly name:string;
  readonly issuerCuit:string; readonly status:string; readonly requestId:string|null; readonly errorCode:string|null; readonly createdAtUtc:string; }
export interface SaasBranch { readonly id:string; readonly name:string; readonly isActive:boolean;
  readonly terminals:readonly {readonly id:string;readonly name:string;readonly isActive:boolean}[]; }
export interface CreateSaasTenant { readonly requestId:string;readonly name:string;readonly code:string;readonly issuerCuit:string;
  readonly adminUsername:string;readonly adminEmail:string;readonly adminPassword:string; }
@Injectable({providedIn:'root'})
export class SaasAdminClient {
  private readonly http=inject(HttpClient);
  private readonly base='/superadmin/api';
  current(){return this.http.get<SaasOperatorSession>(this.base+'/sessions/current');}
  login(credential:string,password:string){return this.http.post<SaasOperatorSession>(this.base+'/sessions',{credential,password});}
  logout(){return this.http.delete<void>(this.base+'/sessions/current');}
  tenants(){return this.http.get<readonly SaasTenant[]>(this.base+'/tenants');}
  create(request:CreateSaasTenant){return this.http.post<{requestId:string;status:string}>(this.base+'/tenants',request);}
  retry(requestId:string){return this.http.post<void>(this.base+'/tenants/'+encodeURIComponent(requestId)+'/retry',{});}
  structure(tenantId:string){return this.http.get<readonly SaasBranch[]>(this.base+'/tenants/'+encodeURIComponent(tenantId)+'/structure');}
}
