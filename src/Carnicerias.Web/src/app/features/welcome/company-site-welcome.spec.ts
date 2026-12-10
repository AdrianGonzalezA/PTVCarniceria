import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting,HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter,Router } from '@angular/router';
import { CompanySiteContext } from '../../core/saas/company-site-context';
import { WelcomePage } from './welcome-page';

describe('company microsite onboarding',()=>{
  it('fixes the company and lets its administrator create the first branch before selecting context',()=>{
    TestBed.configureTestingModule({imports:[WelcomePage],providers:[provideHttpClient(),provideHttpClientTesting(),provideRouter([]),
      {provide:CompanySiteContext,useValue:{code:'PILOTO'}}]});
    const requests=TestBed.inject(HttpTestingController);const navigate=vi.spyOn(TestBed.inject(Router),'navigateByUrl').mockResolvedValue(true);
    const fixture=TestBed.createComponent(WelcomePage);fixture.detectChanges();const root=fixture.nativeElement as HTMLElement;
    requests.expectOne('/api/company-site').flush({code:'PILOTO',branding:{companyId:'company',displayName:'Empresa piloto',screenLogoDataUrl:null,printLogoDataUrl:null,address:null,phone:null}});
    requests.expectOne('/api/health').flush({status:'ready'});
    requests.expectOne('/api/sessions/current').flush(null,{status:401,statusText:'Unauthorized'});fixture.detectChanges();
    const company=root.querySelector<HTMLInputElement>('#company-code')!;expect(company.value).toBe('PILOTO');expect(company.readOnly).toBe(true);
    const fill=(id:string,value:string)=>{const input=root.querySelector<HTMLInputElement>('#'+id)!;input.value=value;input.dispatchEvent(new Event('input'));};
    fill('credential','admin');fill('password','test-password-123');root.querySelector<HTMLFormElement>('.login-form')!.dispatchEvent(new Event('submit',{bubbles:true,cancelable:true}));
    const login=requests.expectOne('/api/sessions');expect(login.request.body.companyCode).toBe('PILOTO');
    login.flush({userId:'user',username:'admin',expiresAtUtc:'2026-12-10T23:00:00Z',context:null});
    requests.expectOne('/api/operational-contexts').flush([]);
    requests.expectOne('/api/company-setup').flush({companyId:'company',name:'Empresa piloto',canCreateFirstBranch:true});fixture.detectChanges();
    expect(root.textContent).toContain('Configurá tu primera sucursal');fill('company-first-branch','Centro');
    root.querySelector<HTMLInputElement>('#company-first-branch')!.closest('form')!.dispatchEvent(new Event('submit',{bubbles:true,cancelable:true}));
    const branch=requests.expectOne('/api/company-setup/branches');expect(branch.request.body).toEqual({name:'Centro'});branch.flush({companyId:'company',branchId:'branch'});
    const context=requests.expectOne('/api/sessions/current/context');expect(context.request.body).toEqual({companyId:'company',branchId:'branch'});
    context.flush({userId:'user',username:'admin',expiresAtUtc:'2026-12-10T23:00:00Z',context:{companyId:'company',branchId:'branch',permissions:['platform.users.manage']}});
    expect(navigate).toHaveBeenCalledWith('/admin');requests.verify();fixture.destroy();
  });
});
