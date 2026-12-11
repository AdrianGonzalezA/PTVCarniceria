import https from 'node:https';import { X509Certificate } from 'node:crypto';import type { TLSSocket } from 'node:tls';
import { verifyPinnedApiCertificate } from './api-certificate-policy';
import { validateActivationReply,type ActivationReply } from './activation-contract';
import type { PendingActivation } from './installation-store';
export async function claimActivation(pending:PendingActivation):Promise<ActivationReply>{
 const {input}=pending;const url=new URL('/tenants/'+input.companyCode+'/api/terminal-activations/claim',input.server);
 const body=JSON.stringify({code:input.code,installationId:pending.installationId,installationSecret:pending.installationSecret});
 const raw=await new Promise<unknown>((resolve,reject)=>{
  let ended=false;const fail=()=>reject(Error('No se pudo activar. Revisá servidor, certificado, conexión y código; podés reintentar desde esta PC.'));
  const request=https.request(url,{method:'POST',agent:false,rejectUnauthorized:!input.fingerprint,headers:{'Content-Type':'application/json','Content-Length':Buffer.byteLength(body)}},response=>{
   if(response.statusCode!==200){response.resume();fail();return;}
   const chunks:Buffer[]=[];let size=0;response.on('data',(chunk:Buffer)=>{size+=chunk.length;if(size>16384){request.destroy();fail();}else chunks.push(chunk);});
   response.on('error',fail);response.on('end',()=>{try{resolve(JSON.parse(Buffer.concat(chunks).toString()) as unknown);}catch{fail();}});
  });
  request.setTimeout(15000,()=>request.destroy());request.on('error',fail);
  request.on('socket',socket=>{(socket as TLSSocket).once('secureConnect',()=>{
   if(ended)return;ended=true;
   if(input.fingerprint){const certificate=(socket as TLSSocket).getPeerCertificate();
    if(!certificate.raw||verifyPinnedApiCertificate(input.server,input.fingerprint,url.hostname,new X509Certificate(certificate.raw).toString())!==0){request.destroy();fail();return;}}
   request.end(body);
  });});
 });
 return validateActivationReply(raw,input.companyCode);
}
