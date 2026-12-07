import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { CompanyProfilePanel } from './company-profile-panel';
import { CompanyBrandingStore } from '../../core/company/company-branding-store';

const profile = { companyId: 'rustica', companyCode: 'RUSTICA', companyName: 'Carniceria Rustica SRL',
  displayName: 'La Rústica', address: null, phone: null, email: null, website: null,
  screenLogoDataUrl: null, printLogoDataUrl: null, updatedAtUtc: '2026-12-07T12:00:00Z', fiscal: null };
describe('CompanyProfilePanel', () => {
  beforeEach(() => TestBed.configureTestingModule({imports: [CompanyProfilePanel],
    providers: [provideRouter([]),provideHttpClient(),provideHttpClientTesting()]}));
  afterEach(() => TestBed.inject(HttpTestingController).verify());
  it('loads persisted company data, recommendations and saves with the revision it read', () => {
    const fixture = TestBed.createComponent(CompanyProfilePanel); fixture.detectChanges();
    const http=TestBed.inject(HttpTestingController);
    http.expectOne('/api/admin/company-profile').flush(profile); fixture.detectChanges();
    const host=fixture.nativeElement as HTMLElement;
    expect(host.textContent).toContain('512'); expect(host.textContent).toContain('384');
    const name=host.querySelector('#company-display-name') as HTMLInputElement;
    expect(name.value).toBe('La Rústica'); name.value='La Rústica Mercado'; name.dispatchEvent(new Event('input'));
    host.querySelector('form')!.dispatchEvent(new Event('submit'));
    const save=http.expectOne('/api/admin/company-profile'); expect(save.request.method).toBe('PUT');
    expect(save.request.body.expectedUpdatedAtUtc).toBe(profile.updatedAtUtc);
    expect(save.request.body.displayName).toBe('La Rústica Mercado');
    save.flush({...profile,displayName:'La Rústica Mercado'}); fixture.detectChanges();
    expect(TestBed.inject(CompanyBrandingStore).current()?.displayName).toBe('La Rústica Mercado');
  });
  it('rejects SVG before reading or sending the upload', () => {
    const fixture=TestBed.createComponent(CompanyProfilePanel); fixture.detectChanges();
    TestBed.inject(HttpTestingController).expectOne('/api/admin/company-profile').flush(profile); fixture.detectChanges();
    const input=fixture.nativeElement.querySelector('#company-screen-logo') as HTMLInputElement;
    Object.defineProperty(input,'files',{value:[new File(['<svg/>'],'logo.svg',{type:'image/svg+xml'})]});
    input.dispatchEvent(new Event('change')); fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('PNG');
    TestBed.inject(HttpTestingController).expectNone(req=>req.method==='PUT');
  });
  it('keeps edits and explains a concurrent save instead of silently replacing them', () => {
    const fixture=TestBed.createComponent(CompanyProfilePanel); fixture.detectChanges();
    const http=TestBed.inject(HttpTestingController);http.expectOne('/api/admin/company-profile').flush(profile);fixture.detectChanges();
    fixture.nativeElement.querySelector('form').dispatchEvent(new Event('submit'));
    http.expectOne('/api/admin/company-profile').flush({}, {status:409,statusText:'Conflict'});fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('otra');
    expect((fixture.nativeElement.querySelector('#company-display-name') as HTMLInputElement).value).toBe('La Rústica');
  });
});
