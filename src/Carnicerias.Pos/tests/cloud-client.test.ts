import { describe, it, expect } from 'vitest';
import { toBackendUrl,toBackendRequest } from '../src/app-protocol';
import { parseDeploymentConfig } from '../src/deployment-config';
import { parseActivationInput, validateActivationReply } from '../src/activation-contract';
describe('cliente SaaS por empresa',()=>{
 it('enruta ventas, documentos y health a empresa fija',()=>{
  expect(toBackendUrl('app://bundle/api/sales?a=1','https://cloud.test','PILOTO')).toBe('https://cloud.test/tenants/PILOTO/api/sales?a=1');
  expect(toBackendUrl('app://bundle/api/health','https://cloud.test','PILOTO')).toBe('https://cloud.test/tenants/PILOTO/api/health/ready');
  expect(toBackendUrl('app://bundle/api/admin/documents/file','https://cloud.test','PILOTO')).toContain('/tenants/PILOTO/api/admin/documents/file');
 });
 it('no permite escapar de empresa ni reenviar cabecera del renderer',()=>{
  expect(toBackendUrl('app://bundle/tenants/TORITO/api/sales','https://cloud.test','PILOTO')).toBeUndefined();
  expect(()=>toBackendUrl('app://bundle/api/sales','https://cloud.test','../TORITO')).toThrow();
  const r=toBackendRequest(new Request('app://bundle/api/sales',{headers:{'X-Pos-Terminal-Credential':'attacker'}}),{backendOrigin:'https://cloud.test',companyCode:'PILOTO',terminalCredential:'trusted'});
  expect(r.headers.get('X-Pos-Terminal-Credential')).toBe('trusted');expect(r.url).toContain('/tenants/PILOTO/');
 });
 it('valida tenant en configuración y conserva legado',()=>{
  expect(parseDeploymentConfig({apiOrigin:'https://cloud.test',companyCode:'PILOTO'},true).companyCode).toBe('PILOTO');
  expect(()=>parseDeploymentConfig({apiOrigin:'https://cloud.test',companyCode:'piloto/otro'},true)).toThrow();
  expect(toBackendUrl('app://bundle/api/sales','https://cloud.test')).toBe('https://cloud.test/api/sales');
 });
 it('acepta servidor HTTPS y código de empresa; rechaza URLs con ruta, credenciales o HTTP',()=>{
  const code='PILOTO.'+'A'.repeat(43);expect(parseActivationInput({server:'https://cloud.test/',code}).companyCode).toBe('PILOTO');
  for(const server of ['http://cloud.test','https://user:pass@cloud.test','https://cloud.test/tenants/OTRO','file:///x'])expect(()=>parseActivationInput({server,code})).toThrow();
  for(const code of ['PILOTO.short','../OTRO.'+'A'.repeat(43)])expect(()=>parseActivationInput({server:'https://cloud.test',code})).toThrow();
 });
 it('rechaza respuestas de otra empresa y tokens inválidos',()=>{
  const value={companyCode:'PILOTO',companyId:'11111111-1111-4111-8111-111111111111',branchId:'22222222-2222-4222-8222-222222222222',terminalId:'33333333-3333-4333-8333-333333333333',companyName:'Piloto',branchName:'Centro',terminalName:'Caja 1',credential:'A'.repeat(43)};
  expect(validateActivationReply(value,'PILOTO').terminalName).toBe('Caja 1');
  expect(()=>validateActivationReply(value,'TORITO')).toThrow();expect(()=>validateActivationReply({...value,credential:'short'},'PILOTO')).toThrow();
 });
});
