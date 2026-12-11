import { mkdir,readFile,open,rename,unlink } from 'node:fs/promises';
import path from 'node:path';import { randomUUID,randomBytes } from 'node:crypto';
import { parseActivationInput,validateActivationReply,type ActivationInput,type ActivatedInstallation } from './activation-contract';
import { parseDeploymentConfig } from './deployment-config';
interface Protector {isEncryptionAvailable():boolean;encryptStringAsync(v:string):Promise<Buffer>;decryptStringAsync(v:Buffer):Promise<{result:string;shouldReEncrypt:boolean}>;}
export interface PendingActivation {input:ActivationInput;installationId:string;installationSecret:string;}
export class ProtectedInstallationStore {
 constructor(private readonly directory:string,private readonly protector:Protector){}
 private async read(name:string):Promise<unknown|undefined>{
  let bytes:Buffer;try{bytes=await readFile(path.join(this.directory,name));}catch(e){if((e as NodeJS.ErrnoException).code==='ENOENT')return undefined;throw e;}
  if(!this.protector.isEncryptionAvailable())throw Error('No está disponible la protección de credenciales de Windows.');
  return JSON.parse((await this.protector.decryptStringAsync(bytes)).result) as unknown;
 }
 private async write(name:string,value:unknown):Promise<void>{
  if(!this.protector.isEncryptionAvailable())throw Error('No está disponible la protección de credenciales de Windows.');
  await mkdir(this.directory,{recursive:true});const bytes=await this.protector.encryptStringAsync(JSON.stringify(value));
  const temporary=path.join(this.directory,'.'+name+'-'+randomUUID());const file=await open(temporary,'wx',0o600);
  try{await file.writeFile(bytes);await file.sync();}finally{await file.close();}
  await rename(temporary,path.join(this.directory,name));
 }
 async load():Promise<ActivatedInstallation|undefined>{
  const raw=await this.read('saas-installation.bin');if(raw===undefined)return undefined;
  const v=raw as ActivatedInstallation;const config=parseDeploymentConfig(v.config,true);
  if(!config.companyCode)throw Error('Configuración de empresa inválida.');
  return {config,identity:validateActivationReply(v.identity,config.companyCode)};
 }
 async resume():Promise<PendingActivation|undefined>{
  const previous=await this.read('activation-pending.bin') as PendingActivation|undefined;if(!previous)return undefined;
  const input=parseActivationInput(previous.input);if(!/^[0-9a-f-]{36}$/i.test(previous.installationId)||!/^[A-Za-z0-9_-]{43}$/.test(previous.installationSecret))throw Error('Intento de activación inválido.');
  return {...previous,input};
 }
 async pending(input:ActivationInput):Promise<PendingActivation>{
  if(await this.load())throw Error('Esta instalación ya pertenece a una caja.');
  const previous=await this.read('activation-pending.bin') as PendingActivation|undefined;
  if(previous&&JSON.stringify(parseActivationInput(previous.input))===JSON.stringify(input)){
   if(!/^[0-9a-f-]{36}$/i.test(previous.installationId)||!/^[A-Za-z0-9_-]{43}$/.test(previous.installationSecret))throw Error('Intento de activación inválido.');
   return previous;
  }
  const pending={input,installationId:randomUUID(),installationSecret:randomBytes(32).toString('base64url')};
  await this.write('activation-pending.bin',pending);return pending;
 }
 async complete(value:ActivatedInstallation):Promise<void>{
  if(await this.load())throw Error('Esta instalación ya pertenece a una caja.');
  await this.write('saas-installation.bin',value);
  await unlink(path.join(this.directory,'activation-pending.bin')).catch(e=>{if((e as NodeJS.ErrnoException).code!=='ENOENT')throw e;});
 }
}
