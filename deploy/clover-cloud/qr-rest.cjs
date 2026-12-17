// Official Cloud REST + Fiserv Custom Tender contract (03/11/2026).
// No fallback to cards, no wallet/card payload returned to RI POS.
const ORIGIN='https://apisandbox.dev.clover.com';
async function jsonRequest(path,input,{method='GET',body,timeout=15000}={}) {
 const response=await fetch(ORIGIN+path,{method,redirect:'error',signal:AbortSignal.timeout(timeout),headers:{
  Authorization:'Bearer '+input.accessToken,'User-Agent':'RI-POS/0.1 (Fiserv QR)',Accept:'application/json',
  'Content-Type':'application/json','X-Clover-Device-Id':input.serialNumber??'',
  'X-POS-Id':'RI-POS-'+input.tenantId+'-'+input.registerId,'X-Clover-Timeout':method==='POST'?'120':'15',
  ...(method==='POST'?{'Idempotency-Key':input.externalId}:{})},...(body?{body:JSON.stringify(body)}:{})});
 let bytes=0;const chunks=[];for await(const chunk of response.body){bytes+=chunk.length;if(bytes>131072)throw Error('QR_RESPONSE_LIMIT');chunks.push(chunk);}
 let data={};try{data=JSON.parse(Buffer.concat(chunks).toString('utf8'));}catch{ }
 return {status:response.status,data};
}
async function prepareQr(input,request=jsonRequest) {
 const tender='ar.com.fiserv.fiservqr.dev.api';
 const tenders=await request('/v3/merchants/'+input.merchantId+'/tenders',input);
 if(tenders.status!==200)throw Error('QR_AVAILABILITY_UNVERIFIED');
 if(!Array.isArray(tenders.data.elements)||!tenders.data.elements.some(t=>t.labelKey===tender&&t.enabled===true))return {available:false,reason:'QR_APP_NOT_AVAILABLE'};
 const devices=await request('/v3/merchants/'+input.merchantId+'/devices',input);
 if(devices.status!==200||!Array.isArray(devices.data.elements))throw Error('QR_DEVICE_UNVERIFIED');
 const device=devices.data.elements.find(d=>d.id===input.deviceId);
 const serial=device?.serialNumber??device?.serial;
 if(typeof serial!=='string'||!/^[A-Za-z0-9_-]{1,100}$/.test(serial))throw Error('QR_DEVICE_SERIAL_REQUIRED');
 return {available:true,input:{...input,serialNumber:serial},body:{final:true,amount:input.amountCents,
  externalPaymentId:input.externalId,externalReferenceId:input.externalReferenceId,
  customTender:tender,customTenderRequired:true,tipAmount:0,
  regionalExtras:{currency:'ARS',argentina:{skipInvoiceDisplay:true,numInstallments:1}}}};
}
async function startQr(input,onOutcome,request=jsonRequest){
 const ready=await prepareQr(input,request);if(!ready.available){onOutcome({result:'FAIL',reason:ready.reason,success:false});return;}
 // A new request is never automatically retried, including timeouts.
 const response=await request('/connect/v1/payments',ready.input,{method:'POST',body:ready.body,timeout:130000});
 if(response.status===209)onOutcome({result:'CANCEL',reason:'USER_CANCELLED',success:false});
 else if([400,415,501].includes(response.status))onOutcome({result:'FAIL',reason:'QR_NOT_SUPPORTED',success:false});
 // Even HTTP200 or SUCCESS is not approval: retrievePayment independently verifies it.
}
module.exports={prepareQr,startQr};
