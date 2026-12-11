import { parseDeploymentConfig, type DeploymentConfig } from './deployment-config';
export interface ActivationInput { server:string; code:string; fingerprint?:string; companyCode:string; }
export interface ActivationReply { companyCode:string;companyId:string;branchId:string;terminalId:string;companyName:string;branchName:string;terminalName:string;credential:string; }
export interface ActivatedInstallation { config:DeploymentConfig; identity:ActivationReply; }
export function parseActivationInput(value:unknown):ActivationInput {
 if(typeof value!=='object'||value===null)throw Error('Ingresá servidor y código de activación.');
 const v=value as Record<string,unknown>;
 if(typeof v.server!=='string'||typeof v.code!=='string')throw Error('Ingresá servidor y código de activación.');
 const code=v.code.trim();const parts=code.split('.');
 if(parts.length!==2||!/^[A-Z0-9](?:[A-Z0-9-]{0,38}[A-Z0-9])?$/.test(parts[0]!)||parts[0]!.length<2||!/^[A-Za-z0-9_-]{43}$/.test(parts[1]!))throw Error('El código de activación no es válido.');
 const fingerprint=typeof v.fingerprint==='string'?v.fingerprint.replace(/:/g,'').trim().toLowerCase():'';
 const config=parseDeploymentConfig({apiOrigin:v.server.trim(),companyCode:parts[0],...(fingerprint?{trustedCertificateSha256:fingerprint}:{})},true);
 if(!config.apiOrigin.startsWith('https://'))throw Error('El servidor debe utilizar HTTPS.');
 return {server:config.apiOrigin,code,companyCode:parts[0]!,...(fingerprint?{fingerprint}:{})};
}
export function validateActivationReply(value:unknown,companyCode:string):ActivationReply {
 if(typeof value!=='object'||value===null)throw Error('Respuesta de activación inválida.');
 const v=value as Record<string,unknown>;
 if(v.companyCode!==companyCode||typeof v.credential!=='string'||!/^[A-Za-z0-9_-]{43}$/.test(v.credential))throw Error('Respuesta de activación inválida.');
 for(const k of ['companyId','branchId','terminalId'])if(typeof v[k]!=='string'||!/^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$/i.test(v[k]))throw Error('Identidad de caja inválida.');
 for(const k of ['companyName','branchName','terminalName'])if(typeof v[k]!=='string'||!v[k].trim()||v[k].length>200)throw Error('Identidad de caja inválida.');
 return v as unknown as ActivationReply;
}
