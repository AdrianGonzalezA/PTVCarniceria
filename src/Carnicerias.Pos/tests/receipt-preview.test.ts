import {describe,it,expect} from 'vitest';
import {createReceiptPreviewHtml} from '../src/receipt-preview';
const ticket={saleId:'preview-ticket',branch:'La Rústica',terminal:'Caja 1',cashier:'demo',confirmedAtUtc:'2026-12-07T16:00:00Z',total:121,changeAmount:0,lines:[{code:'1',name:'Producto <script>demo</script>',unit:'unidad',quantity:1,unitPrice:121,lineTotal:121}],payments:[{method:'cash',tenderedAmount:121,appliedAmount:121}]};
describe('receipt preview',()=>{
 it('renders the existing purchase ticket safely without requiring a download path',async()=>{
 const html=await createReceiptPreviewHtml(ticket);expect(html).not.toContain('preview-ticket');expect(html).toContain('La Rústica');expect(html).toContain('121,00');expect(html).toContain('NO FISCAL');expect(html).toContain('&lt;script&gt;demo&lt;/script&gt;');expect(html).not.toContain('<script>');expect(html).toContain("default-src 'none'");
 });
 it('does not present an invoice awaiting authorization as a non fiscal ticket',async()=>{
 await expect(createReceiptPreviewHtml({...ticket,documentType:'electronicInvoice'})).rejects.toThrow('AUTHORIZED_RECEIPT_REQUIRED');
 });
});