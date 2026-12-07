import { Component,inject,input } from '@angular/core';
import { CompanyBrandingStore } from './company-branding-store';
@Component({
 selector:'app-company-brand',
 template:`@if(store.current();as brand){
  @if(brand.screenLogoDataUrl){<img [src]="brand.screenLogoDataUrl" alt="" width="52" height="52" />}
  <span class="company-wordmark">{{brand.displayName}} @if(subtitle()){<small>· {{subtitle()}}</small>}</span>
 }@else{<span class="company-fallback" aria-hidden="true">C</span><span class="company-wordmark">Carnicerías @if(subtitle()){<small>· {{subtitle()}}</small>}</span>}`,
 styles:[`
 :host{display:inline-flex;align-items:center;gap:.75rem;max-width:100%;min-width:0;color:inherit;}
 img{width:3.25rem;height:3.25rem;object-fit:contain;background:#fff;border-radius:.25rem;padding:.15rem;flex-shrink:0;}
 .company-wordmark{font-weight:700;line-height:1.2;overflow-wrap:anywhere;max-width:22rem;}
 small{display:block;font-size:.7em;font-weight:500;opacity:.8;margin-top:.2rem;}
 .company-fallback{display:grid;place-items:center;width:2rem;height:2rem;background:currentColor;position:relative;color:inherit;border:1px solid currentColor;border-radius:.25rem;font-size:0;}
 @media(max-width:600px){img{width:2.5rem;height:2.5rem}.company-wordmark{max-width:11rem}}
 `],
})
export class CompanyBrand {protected readonly store=inject(CompanyBrandingStore);readonly subtitle=input('');}
