export interface ReceiptCopyPrintResult {readonly status:'submitted'|'canceled';}
interface CopyPrintSurface {print(options:{silent:false;printBackground:true},callback:(success:boolean,failureReason:string)=>void):void;}
export function sendReceiptCopy(surface:CopyPrintSurface):Promise<ReceiptCopyPrintResult>{
 return new Promise((resolve,reject)=>surface.print({silent:false,printBackground:true},(success,reason)=>{
  if(success)resolve({status:'submitted'});
  else if((reason??'').toLowerCase().includes('cancel'))resolve({status:'canceled'});
  else reject(new Error('RECEIPT_COPY_PRINT_FAILED'));
 }));
}
