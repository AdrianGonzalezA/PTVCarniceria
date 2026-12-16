// Isolated server-side sandbox diagnostic. No financial methods are called.
const fs=require('node:fs'),crypto=require('node:crypto');
const {validate,readyProbe}=require('./cloud-probe.cjs');
for(const key of ['log','error','warn','debug','trace','info'])console[key]=()=>{};
const steps=[];
const emit=(result,code)=>process.stdout.write(JSON.stringify({...result,http:steps})+'\n',()=>process.exit(code));
process.on('uncaughtException',()=>emit({status:'probe_failed',payments:false},1));
process.on('unhandledRejection',()=>emit({status:'probe_failed',payments:false},1));
function destination(raw,protocol){const u=new URL(raw);if(u.protocol!==protocol||u.username||u.password||(u.port&&u.port!=='443')||!(u.hostname==='clover.com'||u.hostname.endsWith('.clover.com')))throw Error('INVALID_DESTINATION');return u;}
class Xhr {
 constructor(){this.headers={};this.readyState=0;this.status=0;this.responseText='';}
 open(method,url){if(!['GET','POST','OPTIONS'].includes(method))throw Error('INVALID_METHOD');this.method=method;this.url=destination(url,'https:');}
 setRequestHeader(k,v){this.headers[k]=v;}
 getResponseHeader(k){return this.responseHeaders?.get(k)||null;}
 async send(body){try{const response=await fetch(this.url,{method:this.method,headers:this.headers,body,redirect:'error',signal:AbortSignal.timeout(15000)});this.status=response.status;this.responseHeaders=response.headers;let size=0;const chunks=[];for await(const chunk of response.body){size+=chunk.length;if(size>65536)throw Error('OVERSIZE');chunks.push(chunk);}this.responseText=Buffer.concat(chunks).toString('utf8');}catch{this.status=0;this.responseText='';}steps.push({method:this.method,host:this.url.hostname,status:this.status});this.readyState=4;this.onreadystatechange?.();}
}
async function main(){
 const input=validate(JSON.parse(fs.readFileSync(process.argv[2],'utf8')));
 const WS=require('ws');global.WebSocket=class extends WS {constructor(url,protocols){destination(url,'wss:');super(url,protocols,{followRedirects:false,handshakeTimeout:15000});}};
 const clover=require('remote-pay-cloud');
 const config=new clover.WebSocketCloudCloverDeviceConfigurationBuilder(input.raid,input.deviceId,input.merchantId,input.accessToken).setCloverServer('https://sandbox.dev.clover.com').setFriendlyId('RI-POS-probe-'+crypto.randomUUID()).setForceConnect(false).setReconnectDelay(-1).setHttpSupport(new clover.HttpSupport(Xhr)).build();
 const props={};props[clover.CloverConnectorFactoryBuilder.FACTORY_VERSION]=clover.CloverConnectorFactoryBuilder.VERSION_12;
 const connector=clover.CloverConnectorFactoryBuilder.createICloverConnectorFactory(props).createICloverConnector(config);
 const result=await readyProbe(connector,input.merchantId,clover.remotepay.ICloverConnectorListener.prototype,{timeoutMs:45000,readyDelayMs:8000});emit(result,result.status==='ready'?0:2);
}
if(require.main===module)main().catch(()=>emit({status:'probe_failed',payments:false},1));
module.exports={destination};
