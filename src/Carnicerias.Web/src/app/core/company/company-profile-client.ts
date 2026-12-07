import { HttpClient } from '@angular/common/http';
import { inject,Injectable } from '@angular/core';
import { tap } from 'rxjs';
import { CompanyBrandingStore } from './company-branding-store';
export interface CompanyProfile {
 readonly companyId:string;readonly companyCode:string;readonly companyName:string;readonly displayName:string;
 readonly address:string|null;readonly phone:string|null;readonly email:string|null;readonly website:string|null;
 readonly screenLogoDataUrl:string|null;readonly printLogoDataUrl:string|null;readonly updatedAtUtc:string|null;
 readonly fiscal:{readonly name:string;readonly cuit:string;readonly address:string;readonly iibb:string|null;readonly activityStartDate:string|null}|null;
}
export interface CompanyProfileChanges {readonly companyName:string;readonly displayName:string;readonly address:string|null;
 readonly phone:string|null;readonly email:string|null;readonly website:string|null;readonly screenLogoDataUrl:string|null;
 readonly printLogoDataUrl:string|null;readonly expectedUpdatedAtUtc:string|null;}
@Injectable({providedIn:'root'})
export class CompanyProfileClient {
 private readonly http=inject(HttpClient);private readonly branding=inject(CompanyBrandingStore);
 private readonly endpoint='/api/admin/company-profile';
 load(){return this.http.get<CompanyProfile>(this.endpoint,{withCredentials:true}).pipe(tap(p=>this.remember(p)));}
 save(changes:CompanyProfileChanges){return this.http.put<CompanyProfile>(this.endpoint,changes,{withCredentials:true}).pipe(tap(p=>this.remember(p)));}
 private remember(p:CompanyProfile):void{this.branding.apply({companyId:p.companyId,displayName:p.displayName,
 screenLogoDataUrl:p.screenLogoDataUrl,printLogoDataUrl:p.printLogoDataUrl,address:p.address,phone:p.phone});}
}
