import { DOCUMENT, inject, Injectable } from '@angular/core';
import { HttpInterceptorFn } from '@angular/common/http';

export function parseCompanySiteCode(baseUri: string): string | null {
  try { return /^\/empresas\/([A-Z0-9][A-Z0-9-]{0,38}[A-Z0-9])\/$/.exec(new URL(baseUri).pathname)?.[1] ?? null; }
  catch { return null; }
}
export function companyApiUrl(code:string|null,url:string):string {
  if(!code || !url.startsWith('/api/')) return url;
  return '/tenants/'+code+(url==='/api/health'?'/api/health/ready':url);
}
@Injectable({ providedIn: 'root' })
export class CompanySiteContext {
  readonly code = parseCompanySiteCode(inject(DOCUMENT).baseURI);
  apiUrl(url:string):string { return companyApiUrl(this.code,url); }
}
export const companySiteInterceptor: HttpInterceptorFn = (request, next) => {
  const url = inject(CompanySiteContext).apiUrl(request.url);
  return next(url===request.url?request:request.clone({url}));
};
