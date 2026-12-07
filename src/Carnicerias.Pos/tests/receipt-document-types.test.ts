import {describe,it,expect} from 'vitest';
import {validateReceiptRequest} from '../src/receipt-pdf';
import {createFiscalInvoiceHtml} from '../src/fiscal-invoice';
describe('consumer fiscal identification',()=>{
 it.each([[86,'CUIL'],[87,'CDI']])('accepts and labels authorized document code %s',async(code,label)=>{
  const receipt=validateReceiptRequest({saleId:'ID-DEMO',branch:'La Rústica',terminal:'Caja 1',cashier:'demo',confirmedAtUtc:'2026-12-07T17:00:00Z',total:121,changeAmount:0,
   lines:[{code:'1',name:'Artículo',unit:'unidad',quantity:1,unitPrice:121,lineTotal:121}],payments:[{method:'cash',tenderedAmount:121,appliedAmount:121}],
   fiscal:{saleId:'ID-DEMO',status:'Authorized',total:121,saleDocumentType:'ElectronicInvoice',issuerCuit:'30710106513',issuerName:'La Rústica',issuerAddress:'Domicilio demo',pointOfSale:99,voucherType:6,number:30,issueDate:'2026-12-07',receiverName:null,receiverAddress:null,receiverTaxStatus:'finalConsumer',receiverDocumentType:code,receiverDocumentNumber:20164755100,vatBreakdown:[{ratePercent:21,taxableBase:100,taxAmount:21}],exemptAmount:0,notTaxedAmount:0,cae:'86410975393203',caeExpiry:'2026-12-17'}});
  expect((await createFiscalInvoiceHtml(receipt))).toContain(label+': 20164755100');
 });
});
