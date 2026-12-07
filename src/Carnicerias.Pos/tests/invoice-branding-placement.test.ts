import {describe,it,expect} from 'vitest';
import {validateReceiptRequest} from '../src/receipt-pdf';
import {createFiscalInvoiceHtml} from '../src/fiscal-invoice';
const png='data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAYAAAD0In+KAAAADklEQVR4AWMAgv8MQAAABQQBAEWTFSEAAAAASUVORK5CYII=';
describe('invoice issuer branding placement',()=>{
 it.each([1,6])('places the logo inside the seller box for invoice class %s',async voucherType=>{
 const receipt=validateReceiptRequest({saleId:'preview',branch:'Alta Córdoba',terminal:'Caja 1',cashier:'demo',confirmedAtUtc:'2026-12-07T16:00:00Z',total:121,changeAmount:0,
 lines:[{code:'50001',name:'Producto demo',unit:'unidad',quantity:1,unitPrice:121,lineTotal:121,netAfterDiscount:121,taxableBase:100,taxAmount:21}],payments:[{method:'cash',tenderedAmount:121,appliedAmount:121}],
 companyBranding:{displayName:'Marca comercial distinta',printLogoDataUrl:png,address:null,phone:null},
 fiscal:{saleId:'preview',status:'Authorized',total:121,saleDocumentType:'ElectronicInvoice',issuerCuit:'30710106513',issuerName:'La Rústica',issuerAddress:'Domicilio demo',pointOfSale:99,voucherType,number:29,issueDate:'2026-12-07',receiverName:null,receiverAddress:null,receiverTaxStatus:voucherType===1?'registered':'finalConsumer',receiverDocumentType:voucherType===1?80:99,receiverDocumentNumber:voucherType===1?30710000001:0,vatBreakdown:[{ratePercent:21,taxableBase:100,taxAmount:21}],exemptAmount:0,notTaxedAmount:0,cae:'86410975393203',caeExpiry:'2026-12-17'}});
 const html=await createFiscalInvoiceHtml(receipt),seller=html.match(/<section class="seller">([\s\S]*?)<\/section>/)?.[1];
 expect(seller).toContain('src="'+png+'"');expect(seller).toContain('<div class="issuer">La Rústica</div>');
 expect(html).not.toContain('class="receipt-company"');expect(html).not.toContain('Marca comercial distinta');
 });
});
