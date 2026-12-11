import { describe,it,expect } from 'vitest';
import { mkdtemp,readFile,rm } from 'node:fs/promises';import os from 'node:os';import path from 'node:path';
import { ProtectedInstallationStore } from '../src/installation-store';
const protector={isEncryptionAvailable:()=>true,encryptStringAsync:async(v:string)=>Buffer.from('encrypted:'+Buffer.from(v).toString('base64')),decryptStringAsync:async(v:Buffer)=>({result:Buffer.from(v.toString().slice(10),'base64').toString(),shouldReEncrypt:false})};
describe('persistencia de activación',()=>{
 it('conserva intento durable para repetir después de perder respuesta y guarda vínculo cifrado',async()=>{
 const root=await mkdtemp(path.join(os.tmpdir(),'pos-activation-'));try{
 const a=new ProtectedInstallationStore(root,protector);const input={server:'https://cloud.test',code:'PILOTO.'+'A'.repeat(43),companyCode:'PILOTO'};
 const first=await a.pending(input);const again=await new ProtectedInstallationStore(root,protector).pending(input);
 const resumed=await new ProtectedInstallationStore(root,protector).resume();expect(resumed?.input.code).toBe(input.code);expect(resumed?.installationSecret).toBe(first.installationSecret);
 expect(again.installationId).toBe(first.installationId);expect(again.installationSecret).toBe(first.installationSecret);
 expect((await readFile(path.join(root,'activation-pending.bin'),'utf8'))).not.toContain(input.code);
 }finally{await rm(root,{recursive:true,force:true});}});
 it('no guarda secretos si protección no está disponible',async()=>{
 const root=await mkdtemp(path.join(os.tmpdir(),'pos-activation-'));try{const s=new ProtectedInstallationStore(root,{...protector,isEncryptionAvailable:()=>false});await expect(s.pending({server:'https://cloud.test',code:'PILOTO.'+'A'.repeat(43),companyCode:'PILOTO'})).rejects.toThrow();}finally{await rm(root,{recursive:true,force:true});}});
});
