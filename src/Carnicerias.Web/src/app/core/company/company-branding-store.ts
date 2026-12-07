import { computed,Injectable,signal } from '@angular/core';
export interface CompanyBranding {
 readonly companyId:string; readonly displayName:string; readonly screenLogoDataUrl:string|null;
 readonly printLogoDataUrl:string|null; readonly address:string|null; readonly phone:string|null;
}
@Injectable({providedIn:'root'})
export class CompanyBrandingStore {
 private readonly session=signal<CompanyBranding|null>(null);
 private readonly terminal=signal<CompanyBranding|null>(null);
 readonly current=computed(()=>this.session()??this.terminal());
 apply(value:CompanyBranding|null|undefined):void {this.session.set(value??null);}
 applyTerminal(value:CompanyBranding|null|undefined):void {this.terminal.set(value??null);}
}
