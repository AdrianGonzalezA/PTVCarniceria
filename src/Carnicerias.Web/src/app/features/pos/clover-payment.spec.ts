import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CloverPayment } from './clover-payment';
describe('CloverPayment',()=>{
 beforeEach(()=>TestBed.configureTestingModule({imports:[CloverPayment],providers:[provideHttpClient(),provideHttpClientTesting()]}));
 afterEach(()=>TestBed.inject(HttpTestingController).verify());
 const url='/api/sales/drafts/draft/checkout/checkout/instruments/instrument/clover';
 function setup(checkoutId:string|null=null,phase='Prepared'){
  const f=TestBed.createComponent(CloverPayment);f.componentRef.setInput('draftId','draft');f.componentRef.setInput('checkoutId',checkoutId);
  f.componentRef.setInput('instrumentId','instrument');f.componentRef.setInput('phase',phase);
  f.componentRef.setInput('prepare',()=>Promise.resolve({draftId:'draft',checkoutId:'checkout',instrumentId:'instrument'}));
  f.detectChanges();return {f,http:TestBed.inject(HttpTestingController),page:f.nativeElement as HTMLElement};
 }
 it('sends only the committed operation and receives no provider credentials',async()=>{
  const {f,http,page}=setup();page.querySelector<HTMLButtonElement>('button')!.click();await Promise.resolve();
  const request=http.expectOne(url);expect(request.request.method).toBe('POST');expect(request.request.body).toBeNull();
  request.flush({id:'intent',amount:100,status:'Approved',approved:true,lastReason:'VERIFIED',providerPaymentId:'payment',challenge:null});
  await f.whenStable();f.detectChanges();expect(page.textContent).toContain('Pago verificado');f.destroy();
 });
 it('recovers a pending operation by querying without starting another charge',async()=>{
  const {f,http,page}=setup('checkout','InProcess');http.expectOne(url).flush({id:'intent',amount:100,status:'Pending',approved:false,challenge:null});
  await Promise.resolve();f.detectChanges();Array.from(page.querySelectorAll('button')).find(b=>b.textContent?.includes('Consultar / conciliar'))!.click();
  const check=http.expectOne(url+'/check');expect(check.request.method).toBe('POST');
  http.expectNone(r=>r.url===url&&r.method==='POST');check.flush({id:'intent',status:'Approved',approved:true,challenge:null});
  await f.whenStable();f.destroy();
 });
 it('requires an explicit decision and never enables accepting an offline challenge',async()=>{
  const {f,http,page}=setup('checkout','InProcess');http.expectOne(url).flush({id:'intent',status:'Pending',approved:false,challenge:{id:'challenge',kind:'payment',types:['OFFLINE_CHALLENGE'],signature:null}});
  await Promise.resolve();f.detectChanges();const accept=Array.from(page.querySelectorAll('button')).find(b=>b.textContent?.includes('Confirmar revisión'))!;
  expect(accept.disabled).toBe(true);http.expectNone(r=>r.url.endsWith('/decision'));f.destroy();
 });
});
