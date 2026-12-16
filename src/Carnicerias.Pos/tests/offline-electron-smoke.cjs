// Authorized lab smoke. Electron main process only: never creates a BrowserWindow.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');const {app,session,net,safeStorage}=require('electron');
const inputPath=process.env.CARNICERIAS_OFFLINE_SMOKE_CONFIG;const expected='C:/Proyectos/Carnicerias/.local-backups/clouddev/.secrets/offline-smoke-20261216.json';if(!inputPath||path.resolve(inputPath).toLowerCase()!==path.resolve(expected).toLowerCase())throw Error('Private smoke input required');
const config=JSON.parse(fs.readFileSync(inputPath,'utf8'));if(config.companyCode!=='TORITO'||config.server!=='https://10.10.0.7:18444'||config.operations.length!==2)throw Error('Unexpected smoke scope');
const stage=process.argv[2];if(!['local','lost-ack','recover','verify-recovered'].includes(stage))throw Error('Smoke stage required');
fs.mkdirSync(config.workDirectory,{recursive:true});app.setPath('userData',path.join(config.workDirectory,'profile'));app.disableHardwareAcceleration();
app.whenReady().then(async()=>{
 const {OfflineJournal}=require(config.packageRoot+'/dist/offline-journal.js');const {OfflineCoordinator}=require(config.packageRoot+'/dist/offline-coordinator.js');const {verifyPinnedApiCertificate}=require(config.packageRoot+'/dist/api-certificate-policy.js');
 session.defaultSession.setCertificateVerifyProc((request,done)=>done(verifyPinnedApiCertificate(config.server,config.fingerprint,request.hostname,request.certificate.data)));
 const binding=crypto.createHash('sha256').update(config.server+'|TORITO|'+config.credential).digest('hex');const journal=new OfflineJournal(path.join(config.workDirectory,'journal'),safeStorage,binding);
 let disconnected=false,dropped=false;
 const send=async(request)=>{if(!request.url.startsWith(config.server+'/tenants/TORITO/api/'))throw Error('Unexpected API scope');if(disconnected)throw Error('net::ERR_INTERNET_DISCONNECTED');const response=await net.fetch(request);if(stage==='lost-ack'&&!dropped&&request.url.endsWith('/offline/sales')&&response.ok){await response.clone().text();dropped=true;throw Error('Lost response after server commit');}return response;};
 const coordinator=new OfflineCoordinator(journal,config.server,'TORITO',config.credential,send);
 async function call(suffix,method='GET',body,expectedStatus=200,targetCode='TORITO'){
  const response=await net.fetch(config.server+'/tenants/'+targetCode+'/api'+suffix,{method,headers:{'Content-Type':'application/json','X-Pos-Terminal-Credential':config.credential},...(body===undefined?{}:{body:JSON.stringify(body)}),credentials:'include',signal:AbortSignal.timeout(15000)});
  if(response.status!==expectedStatus){const value=await response.json().catch(()=>null);throw Error('HTTP '+response.status+' '+(value?.error?.code??'UNEXPECTED')+' at '+suffix);}return response.status===204?null:response.json();
 }
 function assert(value,message){if(!value)throw Error(message);}
 if(stage==='local'){
  await call('/sessions','POST',{credential:config.username,password:config.password});await call('/sessions/current/context','PUT',{companyId:config.companyId,branchId:config.branchId});await coordinator.tick();const view=await coordinator.view();assert(view.available,'Offline preparation unavailable: '+(view.error??view.connection));
  disconnected=true;await coordinator.tick();assert((await coordinator.view()).connection==='offline','Network loss not detected');
  for(let i=0;i<2;i++){const selected=config.products[i];const product=view.snapshot.products.find(p=>p.id===selected.id);assert(product&&product.price===selected.price,'Price snapshot mismatch');const cents=Math.floor((Math.round(product.price*100)*Math.round(selected.quantity*1000)+500)/1000);await coordinator.commit({operationId:config.operations[i],cash:cents/100,documentType:'nonFiscalTicket',lines:[{productId:product.id,quantity:selected.quantity}]});}
  await journal.saveDraft({operationId:crypto.randomUUID(),cash:0,documentType:'nonFiscalTicket',lines:[{productId:config.products[0].id,quantity:.5}]});assert((await journal.read()).entries.length===2,'Local journal count mismatch');
 } else if(stage==='lost-ack'){
  const state=await journal.read();const snapshot=state.packets[state.current].snapshot;assert(state.entries.length===2&&!state.entries.some(e=>e.saleId),'Pending sales not recovered after restart');assert(state.drafts[snapshot.shiftId]?.lines[0]?.quantity===.5,'Draft not recovered');await journal.saveDraft({operationId:crypto.randomUUID(),cash:0,documentType:'nonFiscalTicket',lines:[]});
  await coordinator.tick();assert(dropped,'No successful remote commit available to lose its response');assert((await journal.read()).entries.every(e=>!e.saleId),'Lost acknowledgment was incorrectly recorded');
 } else if(stage==='verify-recovered'){
  await coordinator.tick();const state=await journal.read();assert(state.entries.length===2&&state.entries.every(e=>e.saleId),'Recovered journal not durable');assert((await coordinator.view()).pending===0&&!(await coordinator.view()).available,'Revoked cashier remains authorized');const entry=state.entries[0],permit=state.packets[state.current].permit;await call('/offline/sales','POST',{permit,sale:entry.input},403);await call('/offline/sales','POST',{permit,sale:entry.input},401,'PILOTO');
 } else {
  const original=await journal.read();const first=original.entries[0],originalPermit=original.packets[first.leaseId]?.permit;
  for(let i=0;i<5;i++){await coordinator.tick();if((await journal.read()).entries.every(e=>e.saleId))break;await new Promise(r=>setTimeout(r,250));}
  const state=await journal.read();assert(state.entries.length===2&&state.entries.every(e=>e.saleId),'Automatic synchronization did not finish');assert(new Set(state.entries.map(e=>e.saleId)).size===2,'Different local sales share a remote sale');
  const entry=state.entries[0],permit=originalPermit;assert(permit,"Original replay authorization missing");await call('/offline/sales','POST',{permit,sale:{...entry.input,cash:entry.input.cash+1}},409);await call('/offline/sales','POST',{permit,sale:entry.input},401,'PILOTO');
 }
 const state=await journal.read();const report={stage,localSales:state.entries.length,pending:state.entries.filter(e=>!e.saleId).length,lostAckAfterCommit:dropped,realWindowsProtection:true,noWindowsOpened:true,externalProviderCalls:false};fs.writeFileSync(path.join(config.workDirectory,stage+'.json'),JSON.stringify(report,null,2));console.log(JSON.stringify(report));process.exit(0);
}).catch(error=>{console.error('Offline smoke failed: '+error.message);process.exit(1);});
