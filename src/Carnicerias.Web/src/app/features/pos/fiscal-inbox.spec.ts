import { TestBed } from '@angular/core/testing';
import { Observable, of, Subject, throwError } from 'rxjs';
import { FiscalInbox } from './fiscal-inbox';
import { FiscalInboxClient } from '../../core/sales/fiscal-inbox-client';
import { FiscalDocumentClient } from '../../core/sales/fiscal-document-client';
import { ReceiptPdfClient } from '../../core/sales/receipt-pdf-client';
import { vi } from 'vitest';

describe('FiscalInbox', () => {
  const task = {saleId:'sale-a', date:'2026-12-11T13:29:16Z', total:39693.2,
    recipient:'Juan', document:'20000000001', status:'NeedsReconciliation'};
  function setup() {
    const list = vi.fn(() => of({pendingCount:1,totalItems:1,page:1,pageSize:30,items:[task]}));
    const issue = vi.fn<() => Observable<unknown>>(() => new Subject());
    const document = vi.fn<() => Observable<unknown>>(() => of({sale:{id:'sale-a'},fiscal:{status:'Authorized'}}));
    const previewStored = vi.fn().mockResolvedValue(undefined);
    TestBed.configureTestingModule({providers:[
      {provide:FiscalInboxClient,useValue:{list,document}},
      {provide:FiscalDocumentClient,useValue:{issue}},
      {provide:ReceiptPdfClient,useValue:{previewStored}},
    ]});
    const fixture=TestBed.createComponent(FiscalInbox);fixture.detectChanges();
    return {fixture,list,issue,document,previewStored};
  }
  it('shows a durable pending count but never contacts ARCA automatically', async () => {
    const {fixture,issue}=setup();await fixture.whenStable();fixture.detectChanges();
    const bell=fixture.nativeElement.querySelector('.notification-bell') as HTMLButtonElement;
    expect(bell.getAttribute('aria-label')).toContain('1 pendiente');
    bell.click();fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Juan');
    expect(fixture.nativeElement.textContent).toContain('11/12/2026');
    expect(fixture.nativeElement.textContent).not.toContain('sale-a');
    expect(issue).not.toHaveBeenCalled();
  });
  it('keeps a failed task available and lets the cashier close notifications', async () => {
    const {fixture,issue}=setup();issue.mockReturnValue(throwError(()=>({status:409,error:{error:{code:'FISCAL_RECONCILIATION_PENDING'}}})));
    fixture.nativeElement.querySelector('.notification-bell').click();fixture.detectChanges();
    fixture.nativeElement.querySelector('.validate-fiscal-task').click();fixture.detectChanges();
    expect(issue).toHaveBeenCalledExactlyOnceWith('sale-a');
    expect(fixture.nativeElement.textContent).toContain('todavía no');
    expect(fixture.nativeElement.querySelector('.validate-fiscal-task')).not.toBeNull();
    fixture.nativeElement.querySelector('.close-notifications').click();fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.notification-panel')).toBeNull();
  });
  it('does not open a late preview after the inbox is closed', async () => {
    const {fixture,list,document,previewStored}=setup();
    const pending=new Subject<unknown>();document.mockReturnValue(pending);
    list.mockReturnValue(of({pendingCount:0,totalItems:1,page:1,pageSize:30,items:[{...task,status:'Authorized'}]}));
    fixture.nativeElement.querySelector('.notification-bell').click();fixture.detectChanges();
    fixture.nativeElement.querySelector('.view-fiscal-task').click();
    fixture.nativeElement.querySelector('.close-notifications').click();fixture.detectChanges();
    pending.next({sale:{id:'sale-a'},fiscal:{status:'Authorized'}});pending.complete();await fixture.whenStable();
    expect(previewStored).not.toHaveBeenCalled();
  });
  it('explains when the recipient CUIT is the issuer instead of suggesting another blind retry', () => {
    const {fixture,issue}=setup();
    issue.mockReturnValue(throwError(()=>({status:409,error:{error:{code:'FISCAL_RECEIVER_IS_ISSUER'}}})));
    fixture.nativeElement.querySelector('.notification-bell').click();fixture.detectChanges();
    fixture.nativeElement.querySelector('.validate-fiscal-task').click();fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('CUIT del receptor coincide con el emisor');
    expect(issue).toHaveBeenCalledOnce();
  });
  it('keeps the task pending during simulated ARCA disconnection', () => {
    const {fixture,issue}=setup();issue.mockReturnValue(throwError(()=>({status:503,error:{error:{code:'ARCA_SIMULATED_DISCONNECTION'}}})));
    fixture.nativeElement.querySelector('.notification-bell').click();fixture.detectChanges();
    fixture.nativeElement.querySelector('.validate-fiscal-task').click();fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Apagá la desconexión en el simulador');
    expect(fixture.nativeElement.querySelector('.validate-fiscal-task')).not.toBeNull();
  });
  it('opens the stored original only after authorization', async () => {
    const {fixture,list,issue,document,previewStored}=setup();
    issue.mockReturnValue(of({status:'Authorized'}));
    list.mockReturnValueOnce(of({pendingCount:1,totalItems:1,page:1,pageSize:30,items:[task]}));
    list.mockReturnValue(of({pendingCount:0,totalItems:1,page:1,pageSize:30,items:[{...task,status:'Authorized'}]}));
    fixture.nativeElement.querySelector('.notification-bell').click();fixture.detectChanges();
    fixture.nativeElement.querySelector('.validate-fiscal-task').click();fixture.detectChanges();
    const view=fixture.nativeElement.querySelector('.view-fiscal-task') as HTMLButtonElement;
    expect(view).not.toBeNull();view.click();await fixture.whenStable();
    expect(document).toHaveBeenCalledExactlyOnceWith('sale-a');expect(previewStored).toHaveBeenCalledOnce();
  });
});
