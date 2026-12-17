const http=require('node:http'),fs=require('node:fs'),crypto=require('node:crypto');
for(const k of ['log','warn','error','info','debug','trace'])console[k]=()=>{};
const {PaymentSession}=require('./payment-session.cjs');const {startQr}=require('./qr-rest.cjs');const {Xhr,destination}=require('./transport.cjs');
const key=fs.readFileSync('/run/secrets/clover_bridge_key','utf8').trim();if(!/^[a-f0-9]{64}$/.test(key))throw Error('BRIDGE_KEY_INVALID');
const WS=require('ws');global.WebSocket=class extends WS{constructor(url,protocols){destination(url,'wss:');super(url,protocols,{followRedirects:false,handshakeTimeout:15000,maxPayload:1048576});}};
const clover=require('remote-pay-cloud');const sessions=new Map();
const uuid=v=>typeof v==='string'&&/^[a-f0-9-]{36}$/.test(v);
function valid(x){return x&&['start','check','cancel','decision'].includes(x.action)&&uuid(x.tenantId)&&uuid(x.companyId)&&uuid(x.registerId)&&
 /^[A-Z0-9]{13}$/.test(x.clientId??'')&&/^[A-Z0-9]{13}$/.test(x.merchantId??'')&&/^[A-Z0-9]{13}[.][A-Z0-9]{13}$/.test(x.raid??'')&&x.raid.endsWith('.'+x.clientId)&&
 /^[A-Za-z0-9_-]{1,100}$/.test(x.deviceId??'')&&/^[a-f0-9]{32}$/.test(x.externalId??'')&&/^[a-f0-9]{12}$/.test(x.externalReferenceId??'')&&
 Number.isSafeInteger(x.amountCents)&&x.amountCents>0&&x.amountCents<=99999999999&&typeof x.accessToken==='string'&&x.accessToken.length<=4096&&!/\s/.test(x.accessToken)&&x.accessToken.length>0&&
 (!x.paymentMode||['card','qr'].includes(x.paymentMode))&&
 (x.action!=='decision'||(uuid(x.challengeId)&&typeof x.accept==='boolean'));}
function sessionFor(x){
 const id=x.merchantId+':'+x.deviceId,owner=x.tenantId+':'+x.companyId+':'+x.registerId;let cached=sessions.get(id);
 if(cached&&cached.owner!==owner)throw Error('DEVICE_ASSIGNED_ELSEWHERE');
 if(cached&&(!cached.session.ready||cached.token!==x.accessToken)){if(cached.session.busy)throw Error('DEVICE_BUSY');cached.session.dispose();sessions.delete(id);cached=null;}
 if(!cached){
  if(sessions.size>=64)throw Error('CAPACITY');
  const config=new clover.WebSocketCloudCloverDeviceConfigurationBuilder(x.raid,x.deviceId,x.merchantId,x.accessToken)
   .setCloverServer('https://sandbox.dev.clover.com').setFriendlyId('RI-POS-'+x.tenantId+'-'+x.registerId)
   .setForceConnect(false).setReconnectDelay(-1).setHttpSupport(new clover.HttpSupport(Xhr)).build();
  const options={};options[clover.CloverConnectorFactoryBuilder.FACTORY_VERSION]=clover.CloverConnectorFactoryBuilder.VERSION_12;
  const connector=clover.CloverConnectorFactoryBuilder.createICloverConnectorFactory(options).createICloverConnector(config);
  const make=(kind,fields)=>{const r=new clover.remotepay[kind]();for(const [name,value]of Object.entries(fields))r['set'+name](value);if(kind==='SaleRequest')r.setCardEntryMethods(clover.CardEntryMethods.ALL);return r;};
  cached={owner,token:x.accessToken,session:new PaymentSession(connector,make,clover.remotepay.ICloverConnectorListener.prototype,12000,startQr),used:Date.now()};sessions.set(id,cached);
 }
 cached.used=Date.now();return cached.session;
}
function reply(res,status,data){res.writeHead(status,{'Content-Type':'application/json','Cache-Control':'no-store'});res.end(JSON.stringify(data));}
const server=http.createServer(async(req,res)=>{
 if(req.url==='/health'&&req.method==='GET'){reply(res,200,{status:'ready'});return;}
 const auth=req.headers.authorization??'',expected='Bearer '+key;
 if(Buffer.byteLength(auth)!==Buffer.byteLength(expected)||!crypto.timingSafeEqual(Buffer.from(auth),Buffer.from(expected))){reply(res,401,{error:'UNAUTHORIZED'});return;}
 if(req.url!=='/command'||req.method!=='POST'){reply(res,404,{error:'NOT_FOUND'});return;}
 try{
  const chunks=[];let size=0;for await(const chunk of req){size+=chunk.length;if(size>32768){reply(res,413,{error:'TOO_LARGE'});return;}chunks.push(chunk);}
  const x=JSON.parse(Buffer.concat(chunks).toString('utf8'));if(!valid(x)){reply(res,400,{error:'INVALID_COMMAND'});return;}
  if(x.action==='start'){
   const options={headers:{Authorization:'Bearer '+x.accessToken,'User-Agent':'RI-POS/0.1 (region-check)'},redirect:'error',signal:AbortSignal.timeout(10000)};
   const read=async path=>{const r=await fetch('https://apisandbox.dev.clover.com/v3/merchants/'+x.merchantId+path,options);if(!r.ok)throw Error('REGION_UNAVAILABLE');const chunks=[];let n=0;for await(const chunk of r.body){n+=chunk.length;if(n>65536)throw Error('REGION_INVALID');chunks.push(chunk);}return JSON.parse(Buffer.concat(chunks).toString('utf8'));};
   const properties=await read('/properties'),address=await read('/address');
   if(properties.defaultCurrency!=='ARS'||address.country!=='AR'){
    reply(res,200,{status:'Rejected',reason:'MERCHANT_REGION_UNSUPPORTED',externalId:x.externalId,merchantId:x.merchantId,deviceId:x.deviceId});return;
   }
  }
  reply(res,200,await sessionFor(x).command(x.action,x));
 }catch{reply(res,503,{error:'BRIDGE_UNAVAILABLE'});}
});
server.requestTimeout=90000;server.headersTimeout=10000;server.listen(8080,'0.0.0.0');
setInterval(()=>{for(const[id,cached]of sessions)if(!cached.session.busy&&Date.now()-cached.used>900000){cached.session.dispose();sessions.delete(id);}},60000).unref();
process.on('uncaughtException',()=>{process.stdout.write('CLOVER_BRIDGE_FAILURE\n');process.exit(1);});
process.on('unhandledRejection',()=>{process.stdout.write('CLOVER_BRIDGE_FAILURE\n');process.exit(1);});
