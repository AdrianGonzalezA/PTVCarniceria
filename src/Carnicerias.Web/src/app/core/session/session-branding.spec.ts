import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController,provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { PosTerminalClient } from '../pos/pos-terminal-client';
import { SessionClient } from './session-client';
import { CompanyBrandingStore } from '../company/company-branding-store';
describe('session company branding',()=>{
 beforeEach(()=>TestBed.configureTestingModule({providers:[provideHttpClient(),provideHttpClientTesting()]}));
 afterEach(()=>TestBed.inject(HttpTestingController).verify());
 it('refreshes the company logo with the session and clears it on logout',()=>{
  const client=TestBed.inject(SessionClient),http=TestBed.inject(HttpTestingController),store=TestBed.inject(CompanyBrandingStore);
  client.current().subscribe();http.expectOne('/api/sessions/current').flush({context:{companyId:'rustica'},branding:{companyId:'rustica',displayName:'La Rústica',screenLogoDataUrl:null,printLogoDataUrl:null,address:null,phone:null}});
  expect(store.current()?.displayName).toBe('La Rústica');
  client.logout().subscribe();http.expectOne('/api/sessions/current').flush(null);expect(store.current()).toBeNull();
 });
 it('keeps the terminal identity when an unauthenticated session responds later',()=>{
  const http=TestBed.inject(HttpTestingController),store=TestBed.inject(CompanyBrandingStore);
  TestBed.inject(PosTerminalClient).current().subscribe();
  TestBed.inject(SessionClient).current().subscribe({error:()=>undefined});
  http.expectOne('/api/pos-terminals/current').flush({companyId:'rustica',branding:{companyId:'rustica',displayName:'La Rústica',screenLogoDataUrl:null,printLogoDataUrl:null,address:null,phone:null}});
  http.expectOne('/api/sessions/current').flush(null,{status:401,statusText:'Unauthorized'});
  expect(store.current()?.displayName).toBe('La Rústica');
 });
 it('does not keep a previous company when the new session carries no branding',()=>{
  const store=TestBed.inject(CompanyBrandingStore);store.apply({companyId:'a',displayName:'A',screenLogoDataUrl:null,printLogoDataUrl:null,address:null,phone:null});
  TestBed.inject(SessionClient).current().subscribe();TestBed.inject(HttpTestingController).expectOne('/api/sessions/current').flush({context:{companyId:'b'}});
  expect(store.current()).toBeNull();
 });
});
