import {describe,it,expect} from 'vitest';
import {createReceiptPreviewHtml} from '../src/receipt-preview';
import {validateReceiptRequest} from '../src/receipt-pdf';
import {createFiscalQrUrl} from '../src/fiscal-invoice';
const creditNote={returnId:'return-demo',number:26,reason:'Cambio <script>demo</script>',originalVoucherType:6,originalPointOfSale:99,originalNumber:30,originalIssueDate:'2026-12-07'};
const payload={saleId:'sale-demo',documentType:'electronicInvoice',branch:'Alta Córdoba',terminal:'Caja 1',cashier:'demo',confirmedAtUtc:'2026-12-09T11:00:00Z',total:121,changeAmount:0,accountChargeAmount:0,creditAppliedAmount:0,lines:[{code:'001',name:'Asado',unit:'kg',quantity:1,unitPrice:121,lineTotal:121,netAfterDiscount:121,taxableBase:100,taxAmount:21,taxRatePercent:21,taxTreatment:'taxed'}],payments:[{method:'cash',tenderedAmount:121,appliedAmount:121}],creditNote,fiscal:{saleId:'sale-demo',status:'Authorized',saleDocumentType:'ElectronicInvoice',issuerCuit:'30710106513',issuerName:'La Rústica',issuerAddress:'Domicilio demo',issuerIibb:null,issuerActivityStartDate:null,pointOfSale:99,voucherType:8,number:1,issueDate:'2026-12-09',total:121,receiverName:null,receiverAddress:null,receiverTaxStatus:'finalConsumer',receiverDocumentType:99,receiverDocumentNumber:0,vatBreakdown:[{ratePercent:21,taxableBase:100,taxAmount:21}],exemptAmount:0,notTaxedAmount:0,cae:'86491146762477',caeExpiry:'2026-12-19'}} as const;
describe('credit note preview',()=>{
 it('shows the authorized NC, original invoice, amounts and escaped reason without claiming money was refunded',async()=>{
 const html=await createReceiptPreviewHtml(payload);expect(html).toContain('NOTA DE CRÉDITO B');expect(html).toContain('Código Nº 008');expect(html).toContain('00099-00000001');expect(html).toContain('FACTURA B 00099-00000030');expect(html).toContain('86491146762477');expect(html).toContain('&lt;script&gt;demo&lt;/script&gt;');expect(html).not.toContain('<script>');expect(html).toContain('no acredita el reintegro');expect(html).toContain('121,00');
 const url=createFiscalQrUrl(payload.fiscal,payload.total);const qr=JSON.parse(Buffer.from(new URL(url).searchParams.get('p')!,'base64').toString());expect(qr.tipoCmp).toBe(8);expect(qr.nroCmp).toBe(1);expect(qr.importe).toBe(121);
 });
 it('renders credit note A with net amounts and its matching invoice class',async()=>{
 const data={...payload,creditNote:{...creditNote,originalVoucherType:1},fiscal:{...payload.fiscal,voucherType:3,receiverTaxStatus:'registered',receiverDocumentType:80,receiverDocumentNumber:20164755100}};
 const html=await createReceiptPreviewHtml(data);expect(html).toContain('NOTA DE CRÉDITO A');expect(html).toContain('Código Nº 003');expect(html).toContain('FACTURA A 00099-00000030');expect(html).toContain('Precios netos sin IVA');expect(html).toContain('100,00');
 });
 it('accepts full legal names supported by the product, customer and branch catalogs',async()=>{
 const name='Producto '+ 'x'.repeat(151),branch='Sucursal '+ 'x'.repeat(151),customerName='Cliente '+ 'x'.repeat(151);
 const html=await createReceiptPreviewHtml({...payload,branch,customerName,customerCode:'CLIENTE',accountChargeAmount:121,payments:[],lines:[{...payload.lines[0],name}]});expect(html).toContain(name);expect(html).toContain(branch);
 });
 it('does not allow a credit note through ordinary sale printing validation',()=>{expect(()=>validateReceiptRequest(payload)).toThrow();});
 it('requires authorized matching NC and associated original',async()=>{
 await expect(createReceiptPreviewHtml({...payload,fiscal:{...payload.fiscal,status:'NeedsReconciliation'}})).rejects.toThrow();
 await expect(createReceiptPreviewHtml({...payload,creditNote:undefined})).rejects.toThrow();
 await expect(createReceiptPreviewHtml({...payload,creditNote:{...creditNote,originalVoucherType:1}})).rejects.toThrow();
 });
});
