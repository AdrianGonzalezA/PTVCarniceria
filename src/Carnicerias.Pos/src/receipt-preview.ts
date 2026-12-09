import {createFiscalInvoiceHtml} from './fiscal-invoice';
import {createReceiptHtml,validateReceiptRequest} from './receipt-pdf';

export async function createReceiptPreviewHtml(payload:unknown):Promise<string>{
 const receipt=validateReceiptRequest(payload,true);
 if((receipt.documentType==='electronicInvoice'||receipt.documentType==='fiscalTicket')&&!receipt.fiscal)
  throw new Error('AUTHORIZED_RECEIPT_REQUIRED');
 const invoice=receipt.fiscal?.saleDocumentType==='ElectronicInvoice';
 const html=invoice?await createFiscalInvoiceHtml(receipt):createReceiptHtml(receipt);
 const screenStyle='<style>@media screen{html{background:#e5e7eb}body{box-sizing:border-box;width:'+ (invoice?'210':'80') +'mm;max-width:100%;margin:12px auto;padding:'+ (invoice?'12':'3') +'mm;background:white;min-height:100vh;box-shadow:0 2px 12px #0002}}</style>';
 return html.replace('</head>',screenStyle+'</head>');
}
