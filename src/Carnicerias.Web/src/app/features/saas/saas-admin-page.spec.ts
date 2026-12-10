import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { SaasAdminPage } from './saas-admin-page';

describe('SaaS SuperAdmin portal',()=>{
  afterEach(()=>TestBed.inject(HttpTestingController).verify());
  it('registers an asynchronous company without asking SuperAdmin to create branches or boxes',async()=>{
    await TestBed.configureTestingModule({imports:[SaasAdminPage],providers:[provideHttpClient(),provideHttpClientTesting()]}).compileComponents();
    const fixture=TestBed.createComponent(SaasAdminPage);const requests=TestBed.inject(HttpTestingController);
    fixture.detectChanges();requests.expectOne('/superadmin/api/sessions/current').flush({operatorId:'operator',username:'superadmin',expiresAtUtc:'2026-12-10T23:00:00Z'});
    requests.expectOne('/superadmin/api/tenants').flush([]);fixture.detectChanges();
    const root=fixture.nativeElement as HTMLElement;
    [...root.querySelectorAll('button')].find(button=>button.textContent?.trim()==='Nueva empresa')!.click();fixture.detectChanges();
    const fill=(id:string,value:string)=>{const input=root.querySelector<HTMLInputElement>('#'+id)!;input.value=value;input.dispatchEvent(new Event('input'));};
    fill('saas-cuit','20000000001');fill('saas-name','Empresa piloto');fill('saas-code','PILOTO');fill('saas-admin-user','admin');
    fill('saas-admin-email','admin@example.test');fill('saas-admin-password','test-password-123');fixture.detectChanges();
    root.querySelector<HTMLFormElement>('form.manufacturer-form')!.dispatchEvent(new Event('submit',{bubbles:true,cancelable:true}));
    const request=requests.expectOne('/superadmin/api/tenants');expect(request.request.method).toBe('POST');
    expect(request.request.body.initialBranchName).toBeUndefined();expect(request.request.body.initialTerminalName).toBeUndefined();
    expect(request.request.body.requestId).toMatch(/^[0-9a-f-]{36}$/);request.flush({requestId:'request',status:'pending'},{status:202,statusText:'Accepted'});
    requests.expectOne('/superadmin/api/tenants').flush([{tenantId:'tenant',companyId:'company',name:'Empresa piloto',code:'PILOTO',issuerCuit:'20000000001',
      status:'pending',requestId:'request',errorCode:null,createdAtUtc:'2026-12-10T18:00:00Z'}]);fixture.detectChanges();
    expect(root.textContent).toContain('Pendiente');expect(root.textContent).toContain('Alta registrada');
    expect(root.querySelector('a[href="/empresas/PILOTO/"]')).toBeNull();fixture.destroy();
  });
  it('shows company structures as a read-only consultation',async()=>{
    await TestBed.configureTestingModule({imports:[SaasAdminPage],providers:[provideHttpClient(),provideHttpClientTesting()]}).compileComponents();
    const fixture=TestBed.createComponent(SaasAdminPage);const requests=TestBed.inject(HttpTestingController);fixture.detectChanges();
    requests.expectOne('/superadmin/api/sessions/current').flush({operatorId:'op',username:'superadmin',expiresAtUtc:'2026-12-10T23:00:00Z'});
    requests.expectOne('/superadmin/api/tenants').flush([{tenantId:'tenant',companyId:'company',code:'PILOTO',name:'Empresa piloto',issuerCuit:'20000000001',
      status:'ready',requestId:'request',errorCode:null,createdAtUtc:'2026-12-10T18:00:00Z'}]);fixture.detectChanges();
    const root=fixture.nativeElement as HTMLElement;
    [...root.querySelectorAll('button')].find(button=>button.textContent?.trim()==='Ver sucursales y cajas')!.click();
    requests.expectOne('/superadmin/api/tenants/tenant/structure').flush([{id:'branch',name:'Centro',isActive:true,terminals:[{id:'box',name:'Caja 1',isActive:true}]}]);fixture.detectChanges();
    expect(root.textContent).toContain('Centro');expect(root.textContent).toContain('Caja 1');
    expect(root.textContent).not.toContain('Crear caja');expect(root.textContent).not.toContain('Crear sucursal');fixture.destroy();
  });
});
