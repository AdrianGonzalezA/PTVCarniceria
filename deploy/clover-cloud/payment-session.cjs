const crypto=require('node:crypto');
const get=(o,key)=>typeof o?.['get'+key]==='function'?o['get'+key]():undefined;
function proof(payment,input){
 const card=get(payment,'CardTransaction');const device=get(payment,'Device');
 const currency=String(get(card,'Currency')??'').toUpperCase();const qr=input.paymentMode==='qr';
 const qrValid=get(get(payment,'Tender'),'LabelKey')==='ar.com.fiserv.fiservqr.dev.api'&&get(get(payment,'TransactionInfo'),'EntryType')==='QR_CODE';const amount=get(payment,'Amount');const id=get(payment,'Id');
 if(typeof id!=='string'||!(/^[A-Za-z0-9_-]{1,100}$/).test(id)||get(payment,'ExternalPaymentId')!==input.externalId||
   amount!==input.amountCents||!['ARS','032','32'].includes(currency)||get(device,'Id')!==input.deviceId||
   get(payment,'Offline')!==false||get(payment,'VoidPaymentRef')||get(payment,'VoidReason')||
   (get(payment,'Refunds')?.length??0)>0|| (get(payment,'TipAmount')??0)!==0|| (get(payment,'CashbackAmount')??0)!==0||
   (!qr&&(get(card,'State')!=='CLOSED'||get(card,'Type')!=='SALE'||get(card,'Captured')===false))||(qr&&!qrValid))return null;
 return {paymentId:id,amountCents:amount,currency:'ARS',closed:true,offline:false,
   result:get(payment,'Result'),retrieved:true};
}
function signatureView(signature){
 const w=get(signature,'Width'),h=get(signature,'Height'),strokes=get(signature,'Strokes');
 if(!Number.isFinite(w)||!Number.isFinite(h)||w<=0||h<=0||w>4096||h>4096||!Array.isArray(strokes)||strokes.length>100)return null;
 let count=0;const paths=[];
 for(const stroke of strokes){const points=get(stroke,'Points');if(!Array.isArray(points))return null;
  const path=[];for(const point of points){if(++count>5000)return null;const x=get(point,'X'),y=get(point,'Y');
   if(!Number.isFinite(x)||!Number.isFinite(y)||x<0||y<0||x>w||y>h)return null;path.push(Math.round(x)+','+Math.round(y));}
  paths.push(path.join(' '));}
 if(count<2)return null;
 return {width:w,height:h,paths};
}
class PaymentSession {
 constructor(connector,make,baseListener={},timeoutMs=12000,qrStart=null){
  this.qrStart=qrStart;
  this.connector=connector;this.make=make;this.timeoutMs=timeoutMs;this.ready=false;this.waiters=new Map();this.sent=new Set();this.current=null;this.challenge=null;this.finalFailure=null;
  const on=(key,value)=>{const waiter=this.waiters.get(key);if(waiter){this.waiters.delete(key);waiter.resolve(value);}};
  connector.addCloverConnectorListener(Object.assign({},baseListener,{
   onDeviceReady:info=>{this.merchantId=get(info,'MerchantID');this.ready=true;on('ready',true);},
   onDeviceConnected:()=>{},onDeviceDisconnected:()=>{this.ready=false;this.failWaiters();},onDeviceError:()=>{this.ready=false;this.failWaiters();},
   onRetrieveDeviceStatusResponse:r=>on('device',r),onRetrievePaymentResponse:r=>on('payment',r),
   onSaleResponse:r=>{if(this.current&&(get(get(r,'Payment'),'ExternalPaymentId')===this.current.externalId||(this.awaitingResponse===this.current.externalId&&get(r,'Result')==='CANCEL'))){this.finalFailure={externalId:this.current.externalId,result:get(r,'Result'),reason:get(r,'Reason'),success:get(r,'Success')};}},
   onConfirmPaymentRequest:r=>this.captureChallenge('payment',r),
   onVerifySignatureRequest:r=>this.captureChallenge('signature',r)
  }));
 }
 failWaiters(){for(const waiter of this.waiters.values())waiter.reject(Error('DEVICE_UNAVAILABLE'));this.waiters.clear();}
 wait(key,invoke){return new Promise((resolve,reject)=>{const timer=setTimeout(()=>{this.waiters.delete(key);reject(Error('DEVICE_TIMEOUT'));},this.timeoutMs);
  this.waiters.set(key,{resolve:value=>{clearTimeout(timer);resolve(value);},reject:error=>{clearTimeout(timer);reject(error);}});
  try{invoke();}catch{clearTimeout(timer);this.waiters.delete(key);reject(Error('DEVICE_UNAVAILABLE'));}});}
 async connect(){if(this.ready)return;await this.wait('ready',()=>this.connector.initializeConnection());}
 captureChallenge(kind,request){
  const payment=get(request,'Payment');if(!this.current||get(payment,'ExternalPaymentId')!==this.current.externalId||get(payment,'Amount')!==this.current.amountCents)return;
  const types=(get(request,'Challenges')??[]).map(c=>get(c,'Type')).map(t=>typeof t==='string'?t:get(t,'ChallengeType'));
  const view=kind==='signature'?signatureView(get(request,'Signature')):null;
  const same=this.challenge?.paymentId===get(payment,'Id')&&this.challenge.kind===kind&&JSON.stringify(this.challenge.types)===JSON.stringify(types)&&JSON.stringify(this.challenge.signature)===JSON.stringify(view);
  if(!same)this.challenge={id:crypto.randomUUID(),kind,paymentId:get(payment,'Id'),types,request,
    signature:view};
  else this.challenge.request=request;
 }
 publicChallenge(){if(!this.challenge)return null;const c=this.challenge;return {id:c.id,kind:c.kind,types:c.types,signature:c.signature};}
 result(input,status,reason,extra={}){return {status,reason,externalId:input.externalId,merchantId:input.merchantId,deviceId:input.deviceId,...extra};}
 async query(input){
  const stateResponse=await this.wait('device',()=>this.connector.retrieveDeviceStatus(this.make('RetrieveDeviceStatusRequest',{SendLastMessage:true})));
  if(get(stateResponse,'Success')!==true)return {status:'NeedsReconciliation',reason:'DEVICE_STATE_UNVERIFIED'};
  const state=get(stateResponse,'State');const stateId=get(get(stateResponse,'Data'),'ExternalPaymentId');
  if(state!=='IDLE'&&stateId&&stateId!==input.externalId)return {state,status:'NeedsReconciliation',reason:'OTHER_PAYMENT_ACTIVE'};
  const response=await this.wait('payment',()=>this.connector.retrievePayment(this.make('RetrievePaymentRequest',{ExternalPaymentId:input.externalId})));
  const semanticResult=['NOT_FOUND','IN_PROGRESS'].includes(get(response,'QueryStatus'))&&get(response,'Result')==='FAIL';
  if(get(response,'ExternalPaymentId')!==input.externalId||(get(response,'Success')!==true&&!semanticResult))return {state,status:'NeedsReconciliation',reason:'QUERY_NOT_VERIFIED',diagnostic:{query:get(response,'QueryStatus'),result:get(response,'Result'),success:get(response,'Success'),idMatches:get(response,'ExternalPaymentId')===input.externalId}};
  const query=get(response,'QueryStatus');
  if(query==='FOUND'){
   const p=proof(get(response,'Payment'),input);
   if(!p)return {state,status:'NeedsReconciliation',reason:'PAYMENT_MISMATCH'};
   if(state==='IDLE'&&p.result==='SUCCESS')return {state,status:'Approved',proof:p};
   if(state==='IDLE'&&p.result==='FAIL')return {state,status:'Rejected',reason:'PAYMENT_DECLINED'};
  }
  if(query==='NOT_FOUND'&&state==='IDLE'&&this.finalFailure?.externalId===input.externalId&&this.finalFailure.success===false&&
    (this.finalFailure.result==='CANCEL'||['DECLINED','USER_CANCELLED','USER_CANCELED','QR_APP_NOT_AVAILABLE','QR_NOT_SUPPORTED'].includes(this.finalFailure.reason)))
   return {state,query,status:'Rejected',reason:this.finalFailure.result==='CANCEL'?'PAYMENT_CANCELED':this.finalFailure.reason};
  return {state,deviceExternalId:stateId,query,status:'Pending',reason:query==='NOT_FOUND'?'AWAITING_CONFIRMATION':'FINISH_ON_DEVICE'};
 }
 async command(action,input){
  if(this.busy)return this.result(input,'Pending','DEVICE_BUSY');this.busy=true;
  try{
   await this.connect();if(this.merchantId!==input.merchantId)return this.result(input,'NeedsReconciliation','MERCHANT_MISMATCH');
   this.current=input;
   const found=await this.query(input);
   if(found.status==='Approved'||found.status==='Rejected'){
    this.challenge=null;this.awaitingResponse=null;if(found.state==='IDLE'&&typeof this.connector.showWelcomeScreen==='function')this.connector.showWelcomeScreen();return this.result(input,found.status,found.reason??'VERIFIED',found.proof??{});
   }
   if(input.paymentMode!=='qr'&&action!=='start'&&found.query==='NOT_FOUND'&&found.state==='IDLE'&&Number.isFinite(Date.parse(input.sentAtUtc))&&Date.now()-Date.parse(input.sentAtUtc)>=90000)
    return this.result(input,'Rejected','PAYMENT_ABSENT_CONFIRMED');
   if(action==='start'){
    if(this.sent.has(input.externalId)||found.state!=='IDLE'||found.query!=='NOT_FOUND')return this.result(input,found.status,found.reason);
    this.sent.add(input.externalId);this.finalFailure=null;
    if(input.paymentMode==='qr'){
     if(!this.qrStart)return this.result(input,'Rejected','QR_NOT_SUPPORTED');
     this.awaitingResponse=input.externalId;
     void this.qrStart(input,outcome=>{this.finalFailure={externalId:input.externalId,...outcome};}).catch(()=>{});
     return this.result(input,'Pending','QR_REQUESTED');
    }
    const sale=this.make('SaleRequest',{ExternalId:input.externalId,ExternalReferenceId:input.externalReferenceId,Amount:input.amountCents,
      AllowOfflinePayment:false,ForceOfflinePayment:false,ApproveOfflinePaymentWithoutPrompt:false,AutoAcceptPaymentConfirmations:false,
      AutoAcceptSignature:false,SignatureEntryLocation:'ON_SCREEN',DisableCashback:true,DisableDuplicateChecking:false,
      TipAmount:0,TipMode:'NO_TIP',RegionalExtras:{'com.clover.regionalextras.EXTRA_CURRENCY':'ARS','com.clover.regionalextras.ar.FISCAL_INVOICE_NUMBER_KEY':'com.clover.regionalextras.ar.SKIP_FISCAL_INVOICE_NUMBER_SCREEN_VALUE','com.clover.regionalextras.ar.INSTALLMENT_NUMBER_KEY':'1'}});
    this.awaitingResponse=input.externalId;this.connector.sale(sale);return this.result(input,'Pending','COMPLETE_ON_DEVICE');
   }
   if(action==='decision'){
    const c=this.challenge;
    if(!c||c.id!==input.challengeId)return this.result(input,'Pending','CHALLENGE_CHANGED');
    // Never permit offline acceptance in this online-only first version.
    if(input.accept&&(c.types.includes('OFFLINE_CHALLENGE')||(c.kind==='payment'&&(c.types.length===0||c.types.some(t=>t!=='DUPLICATE_CHALLENGE')))))return this.result(input,'Pending','OFFLINE_NOT_ALLOWED',{challenge:this.publicChallenge()});
    if(c.kind==='signature'){
     if(input.accept&&!c.signature)return this.result(input,'Pending','SIGNATURE_UNAVAILABLE',{challenge:this.publicChallenge()});
     this.connector[input.accept?'acceptSignature':'rejectSignature'](c.request);
    }else if(input.accept){this.connector.acceptPayment(get(c.request,'Payment'));}
    else{this.connector.rejectPayment(get(c.request,'Payment'),get(c.request,'Challenges'));}
    this.challenge=null;return this.result(input,'Pending','DECISION_SENT');
   }
   if(action==='cancel'){
    // Cancel input only; never resetDevice or cancel another transaction.
    if(found.state!=='IDLE'&&found.deviceExternalId===input.externalId)this.connector.invokeInputOption(this.make('InputOption',{KeyPress:'ESC'}));
    return this.result(input,'Pending','CANCEL_AWAITING_CONFIRMATION');
   }
   return this.result(input,found.status,found.reason,{challenge:this.publicChallenge(),diagnostic:found.diagnostic});
  }catch{return this.result(input,'NeedsReconciliation','DEVICE_UNAVAILABLE');}finally{this.busy=false;}
 }
 dispose(){this.failWaiters();this.connector.dispose();}
}
module.exports={PaymentSession,proof,signatureView};
