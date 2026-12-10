import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { CompanySiteContext, companySiteInterceptor, parseCompanySiteCode, companyApiUrl } from './company-site-context';

describe('company microsite routing', () => {
  it('accepts only a canonical company base path', () => {
    expect(parseCompanySiteCode('https://cloud.test/empresas/PILOTO/')).toBe('PILOTO');
    expect(parseCompanySiteCode('https://cloud.test/empresas/piloto/')).toBeNull();
    expect(parseCompanySiteCode('https://cloud.test/')).toBeNull();
    expect(parseCompanySiteCode('app://bundle/')).toBeNull();
  });
  it('keeps download links inside the company microsite',()=>{
    for(const path of ['/api/inventory/transfers/transfer/export','/api/inventory/receipts/receipt/import/template']){
      expect(companyApiUrl('OTRA',path)).toBe('/tenants/OTRA'+path);expect(companyApiUrl(null,path)).toBe(path);
    }
  });
  it('routes business requests without changing operator or external URLs', () => {
    TestBed.configureTestingModule({providers:[provideHttpClient(withInterceptors([companySiteInterceptor])),provideHttpClientTesting(),
      {provide:CompanySiteContext,useValue:{code:'PILOTO',apiUrl:(url:string)=>companyApiUrl('PILOTO',url)}}]});
    const http=TestBed.inject(HttpClient);const requests=TestBed.inject(HttpTestingController);
    http.get('/api/catalog/categories').subscribe();requests.expectOne('/tenants/PILOTO/api/catalog/categories').flush([]);
    http.get('/api/health').subscribe();requests.expectOne('/tenants/PILOTO/api/health/ready').flush({status:'ready'});
    http.get('/superadmin/api/tenants').subscribe();requests.expectOne('/superadmin/api/tenants').flush([]);
    http.get('https://other.test/api/catalog').subscribe();requests.expectOne('https://other.test/api/catalog').flush([]);
    requests.verify();
  });
});
