const {app,safeStorage,net,session}=require('electron');const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../../../.local-backups/clouddev');const testId=process.argv.find(a=>a.startsWith('--test-id='))?.slice(10)??'initial';if(!/^[a-z0-9-]{1,30}$/.test(testId))throw Error('Invalid test id');const directory=root+'/.secrets/activation-native-smoke-'+testId;fs.mkdirSync(directory,{recursive:true});app.setPath('userData',directory);app.setPath('sessionData',directory);
const packaged=root+'/installer-20261211-03/native/resources/app.asar/dist/';const phase=process.argv.find(a=>a.startsWith('--phase=')).slice(8);
const {ProtectedInstallationStore}=require(packaged+'installation-store.js');const {parseActivationInput}=require(packaged+'activation-contract.js');const {claimActivation}=require(packaged+'activation-transport.js');const {toBackendRequest}=require(packaged+'app-protocol.js');const {fetchAssignedDevices}=require(packaged+'terminal-devices.js');const {verifyPinnedApiCertificate}=require(packaged+'api-certificate-policy.js');
app.whenReady().then(async()=>{
 const input=JSON.parse(fs.readFileSync(root+'/.secrets/activation-client-input.json','utf8'));const store=new ProtectedInstallationStore(directory,safeStorage);
 if(phase==='claim-lost'){
  const pending=await store.pending(parseActivationInput(input));const response=await claimActivation(pending);
  fs.writeFileSync(directory+'/expected-hash',crypto.createHash('sha256').update(response.credential).digest('hex'));if(await store.load())throw Error('Unexpected complete');
 }else if(phase==='recover'){
  const pending=await store.resume();if(!pending)throw Error('Missing durable retry');const response=await claimActivation(pending);
  if(crypto.createHash('sha256').update(response.credential).digest('hex')!==fs.readFileSync(directory+'/expected-hash','utf8'))throw Error('Changed credential on retry');
  await store.complete({config:{apiOrigin:pending.input.server,companyCode:pending.input.companyCode,trustedCertificateSha256:pending.input.fingerprint},identity:response});
 }else if(phase==='restart'){
  const installed=await store.load();if(!installed||installed.config.companyCode!=='PILOTO')throw Error('Missing installation');
  session.defaultSession.setCertificateVerifyProc((r,callback)=>callback(verifyPinnedApiCertificate(installed.config.apiOrigin,installed.config.trustedCertificateSha256,r.hostname,r.certificate.data)));
  const config={backendOrigin:installed.config.apiOrigin,companyCode:installed.config.companyCode,terminalCredential:installed.identity.credential};
  async function call(url,method='GET',body){const r=await net.fetch(toBackendRequest(new Request('app://bundle/api/'+url,{method,credentials:'include',headers:{'Content-Type':'application/json'},...(body?{body:JSON.stringify(body)}:{})}),config));if(!r.ok)throw Error('Native request '+url+' returned '+r.status);return r.status===204?null:await r.json();}
  const terminal=await call('pos-terminals/current');if(terminal.id!==installed.identity.terminalId||terminal.companyId!==installed.identity.companyId)throw Error('Wrong tenant');
  const devices=await fetchAssignedDevices(installed.config.apiOrigin,installed.identity.credential,r=>net.fetch(r),'PILOTO');if(devices.scale!==null||devices.printer!==null)throw Error('Unexpected test peripherals');
  await call('sessions','POST',{credential:'admin',password:input.password});const current=await call('sessions/current');if(!current.userId)throw Error('Cookie/session missing');
  await call('sessions/current/context','PUT',{companyId:installed.identity.companyId,branchId:installed.identity.branchId});const bound=await call('sessions/current');if(bound.context.companyId!==installed.identity.companyId)throw Error('Wrong business context');
  await call('sessions/current','DELETE');fs.writeFileSync(root+'/installer-20261211-03/native-activation-smoke.json',JSON.stringify({actualWindowsProtection:true,claimResponseLost:true,recoveredAcrossProcesses:true,restartedWithoutActivationCode:true,tenantPinned:true,peripheralsRoute:true,nativeLoginCookiesAndContext:true,windowsCreated:0},null,2));
 }else throw Error('Unknown phase');console.log('Verificación nativa '+phase+' correcta; sin ventanas ni credenciales en salida.');app.quit();
}).catch(error=>{console.error(error.message);app.exit(1);});
