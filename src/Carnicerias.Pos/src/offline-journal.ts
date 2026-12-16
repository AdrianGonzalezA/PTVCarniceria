import {mkdir,readFile,stat,open,rename,unlink} from 'node:fs/promises';
import path from 'node:path';import {randomUUID,createHash} from 'node:crypto';
import {parseAssignedDevices,type AssignedDevices} from './terminal-devices';
export interface OfflineProduct {id:string;code:string;name:string;unit:string;saleMode:number;price:number;taxRuleId:string;taxTreatment:number;taxRate:number;codes?:string[];}
export interface OfflineSnapshot {id:string;companyId:string;branchId:string;terminalId:string;cashierId:string;shiftId:string;priceListId:string;companyName:string;branchName:string;terminalName:string;cashierName:string;issuedAtUtc:string;expiresAtUtc:string;maximumSale:number;manualWeightsAllowed?:boolean;products:OfflineProduct[];}
export interface OfflinePacket {permit:string;snapshot:OfflineSnapshot;devices:AssignedDevices;}
export interface OfflineInput {operationId:string;occurredAtUtc:string;cash:number;documentType:'electronicInvoice'|'nonFiscalTicket';lines:{productId:string;quantity:number;weightSource?:"manual"|"scale";weighingToken?:string}[];}
export interface OfflineEntry {input:OfflineInput;leaseId:string;sequence:number;total:number;change:number;cashierId:string;shiftId:string;companyName:string;branchName:string;terminalName:string;cashierName:string;lines:{code:string;name:string;unit:string;quantity:number;unitPrice:number;lineTotal:number}[];saleId?:string;error?:string;}
interface JournalState {version:1;binding:string;enabled:boolean;nextSequence:number;current?:string;offset:number;lastUtc:string;packets:Record<string,OfflinePacket>;entries:OfflineEntry[];drafts:Record<string,Omit<OfflineInput,"occurredAtUtc">>;}
interface Protector {isEncryptionAvailable():boolean;encryptStringAsync(s:string):Promise<Buffer>;decryptStringAsync(b:Buffer):Promise<{result:string;shouldReEncrypt:boolean}>;}
const uuid=/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
export function validateOfflinePacket(raw:unknown):OfflinePacket {
 const p=raw as OfflinePacket;const s=p?.snapshot;
 if(typeof p?.permit!=='string'||p.permit.length>2_000_000||!s||![s.id,s.companyId,s.branchId,s.terminalId,s.cashierId,s.shiftId,s.priceListId].every(x=>typeof x==='string'&&uuid.test(x))||!Number.isFinite(Date.parse(s.issuedAtUtc))||!Number.isFinite(Date.parse(s.expiresAtUtc))||Date.parse(s.expiresAtUtc)<=Date.parse(s.issuedAtUtc)||!Number.isFinite(s.maximumSale)||s.maximumSale<=0||!Array.isArray(s.products)||s.products.length<1||s.products.length>5000||new Set(s.products.map(x=>x.id)).size!==s.products.length)throw Error('OFFLINE_SNAPSHOT_INVALID');
 for(const item of s.products)if(!uuid.test(item.id)||typeof item.code!=='string'||typeof item.name!=='string'||!Number.isFinite(item.price)||item.price<=0||item.price>1_000_000||Math.abs(item.price*100-Math.round(item.price*100))>0.00001||![0,1].includes(item.saleMode))throw Error('OFFLINE_SNAPSHOT_INVALID');
 return {...p,devices:parseAssignedDevices({devices:p.devices})};
}
function normalize(input:OfflineInput):OfflineInput {
 if(!input||!uuid.test(input.operationId)||!Number.isFinite(Date.parse(input.occurredAtUtc))||!Number.isFinite(input.cash)||input.cash<=0||input.cash>20_000_000||Math.abs(input.cash*100-Math.round(input.cash*100))>0.00001||!['electronicInvoice','nonFiscalTicket'].includes(input.documentType)||!Array.isArray(input.lines)||input.lines.length<1||input.lines.length>100||new Set(input.lines.map(x=>x.productId)).size!==input.lines.length)throw Error('OFFLINE_SALE_INVALID');
 for(const l of input.lines)if(!uuid.test(l.productId)||!Number.isFinite(l.quantity)||l.quantity<=0||l.quantity>10000||Math.abs(l.quantity*1000-Math.round(l.quantity*1000))>0.00001)throw Error('OFFLINE_SALE_INVALID');
 return {operationId:input.operationId,occurredAtUtc:new Date(input.occurredAtUtc).toISOString(),cash:input.cash,documentType:input.documentType,lines:input.lines.map(x=>({productId:x.productId,quantity:x.quantity,weightSource:x.weightSource??"manual"}))};
}
const hash=(input:OfflineInput)=>createHash('sha256').update(JSON.stringify(input)).digest('hex');
export class OfflineJournal {
 private tail:Promise<unknown>=Promise.resolve();
 constructor(private readonly directory:string,private readonly protector:Protector,private readonly binding:string,private readonly clock:()=>Date=()=>new Date(),private readonly beforeWrite:()=>Promise<void>=async()=>{}){}
 async read():Promise<JournalState>{
  let bytes:Buffer;const file=path.join(this.directory,'offline-sales.bin');
  try{if((await stat(file)).size>32*1024*1024)throw Error('OFFLINE_JOURNAL_TOO_LARGE');bytes=await readFile(file);}catch(e){if((e as NodeJS.ErrnoException).code==='ENOENT')return {version:1,binding:this.binding,enabled:false,nextSequence:1,offset:0,lastUtc:'',packets:{},entries:[],drafts:{}};throw e;}
  if(!this.protector.isEncryptionAvailable())throw Error('OFFLINE_ENCRYPTION_UNAVAILABLE');
  const state=JSON.parse((await this.protector.decryptStringAsync(bytes)).result) as JournalState;
  if(state.version!==1||state.binding!==this.binding||!Array.isArray(state.entries)||state.entries.length>5000||!Number.isSafeInteger(state.nextSequence)||state.nextSequence<1||!state.packets||!state.drafts||new Set(state.entries.map(x=>x.input.operationId)).size!==state.entries.length)throw Error('OFFLINE_JOURNAL_INVALID');
  for(const packet of Object.values(state.packets))validateOfflinePacket(packet);
  try{const marker=path.join(this.directory,"offline-active");if((await stat(marker)).size>64)throw Error("OFFLINE_AUTHORIZATION_INVALID");state.enabled=state.enabled&&(await readFile(marker,"utf8"))===state.current;}catch(e){if((e as NodeJS.ErrnoException).code==="ENOENT")state.enabled=false;else throw e;}
  return state;
 }
 private async save(state:JournalState):Promise<void>{
  if(!this.protector.isEncryptionAvailable())throw Error('OFFLINE_ENCRYPTION_UNAVAILABLE');
  const bytes=await this.protector.encryptStringAsync(JSON.stringify(state));if(bytes.length>32*1024*1024)throw Error('OFFLINE_JOURNAL_FULL');
  await mkdir(this.directory,{recursive:true});await this.beforeWrite();const temporary=path.join(this.directory,'.offline-'+randomUUID());
  try{const handle=await open(temporary,'wx',0o600);try{await handle.writeFile(bytes);await handle.sync();}finally{await handle.close();}await rename(temporary,path.join(this.directory,'offline-sales.bin'));}
  finally{await unlink(temporary).catch(e=>{if((e as NodeJS.ErrnoException).code!=='ENOENT')throw e;});}
 }
 private change<T>(action:(s:JournalState)=>T|Promise<T>):Promise<T>{
  const result=this.tail.then(async()=>{const s=await this.read();const value=await action(s);await this.save(s);return value;});this.tail=result.catch(()=>undefined);return result;
 }
 async prepare(raw:OfflinePacket):Promise<void>{const packet=validateOfflinePacket(raw);await this.change(s=>{if(s.current){const old=s.packets[s.current]?.snapshot;if(!old||old.companyId!==packet.snapshot.companyId||old.terminalId!==packet.snapshot.terminalId)throw Error('OFFLINE_IDENTITY_MISMATCH');}s.packets[packet.snapshot.id]=packet;s.current=packet.snapshot.id;s.offset=Date.parse(packet.snapshot.issuedAtUtc)-this.clock().getTime();s.lastUtc=packet.snapshot.issuedAtUtc;s.enabled=true;this.prune(s);});const marker=path.join(this.directory,".active-"+randomUUID());try{const handle=await open(marker,"wx",0o600);try{await handle.writeFile(packet.snapshot.id);await handle.sync();}finally{await handle.close();}await rename(marker,path.join(this.directory,"offline-active"));}finally{await unlink(marker).catch(e=>{if((e as NodeJS.ErrnoException).code!=="ENOENT")throw e;});}}
 async saveDraft(raw:Omit<OfflineInput,'occurredAtUtc'>):Promise<void>{await this.change(s=>{if(!s.enabled||!uuid.test(raw.operationId)||!Array.isArray(raw.lines)||raw.lines.length>100||!Number.isFinite(raw.cash)||raw.cash<0||!['electronicInvoice','nonFiscalTicket'].includes(raw.documentType)||raw.lines.some(l=>!uuid.test(l.productId)||!Number.isFinite(l.quantity)||l.quantity<0||l.quantity>10000))throw Error('OFFLINE_DRAFT_INVALID');const current=s.current?s.packets[s.current]?.snapshot:undefined;if(!current)throw Error("OFFLINE_NOT_PREPARED");s.drafts[current.shiftId]={operationId:raw.operationId,cash:raw.cash,documentType:raw.documentType,lines:raw.lines.map(l=>({productId:l.productId,quantity:l.quantity}))};});}
 async disable():Promise<void>{await unlink(path.join(this.directory,"offline-active")).catch(e=>{if((e as NodeJS.ErrnoException).code!=="ENOENT")throw e;});await this.change(s=>{s.enabled=false;});}
 private prune(s:JournalState):void{const needed=new Set([s.current,...s.entries.filter(e=>!e.saleId).map(e=>e.leaseId)]);for(const id of Object.keys(s.packets))if(!needed.has(id))delete s.packets[id];}
 async append(raw:OfflineInput):Promise<OfflineEntry>{const input=normalize(raw);return this.change(s=>{
  const previous=s.entries.find(e=>e.input.operationId===input.operationId);if(previous){if(hash(previous.input)!==hash(input)||previous.cashierId!==s.packets[s.current??'']?.snapshot.cashierId||previous.shiftId!==s.packets[s.current??'']?.snapshot.shiftId)throw Error('OFFLINE_IDEMPOTENCY_CONFLICT');return previous;}
  const packet=s.current?s.packets[s.current]:undefined;const now=this.clock().getTime()+s.offset;
  if(!s.enabled||!packet||now>Date.parse(packet.snapshot.expiresAtUtc)||now<Date.parse(packet.snapshot.issuedAtUtc)-1000||s.lastUtc&&now<Date.parse(s.lastUtc)-1000||Date.parse(input.occurredAtUtc)<Date.parse(packet.snapshot.issuedAtUtc)||Date.parse(input.occurredAtUtc)>Date.parse(packet.snapshot.expiresAtUtc)||Date.parse(input.occurredAtUtc)>now+300000)throw Error('OFFLINE_AUTHORIZATION_EXPIRED');
  if(s.entries.length>=5000||s.entries.filter(e=>!e.saleId).length>=1000)throw Error('OFFLINE_JOURNAL_FULL');
  const lines=input.lines.map(l=>{const p=packet.snapshot.products.find(p=>p.id===l.productId);if(!p||p.saleMode===1&&!Number.isInteger(l.quantity))throw Error('OFFLINE_PRODUCT_INVALID');return {code:p.code,name:p.name,unit:p.unit,quantity:l.quantity,unitPrice:p.price,lineTotal:Math.floor((Math.round(p.price*100)*Math.round(l.quantity*1000)+500)/1000)/100};});
  const cents=lines.reduce((v,l)=>v+Math.round(l.lineTotal*100),0);if(cents<=0||cents>Math.round(packet.snapshot.maximumSale*100)||Math.round(input.cash*100)<cents)throw Error('OFFLINE_CASH_INVALID');
  const entry:OfflineEntry={input,leaseId:packet.snapshot.id,sequence:s.nextSequence++,total:cents/100,change:(Math.round(input.cash*100)-cents)/100,lines,cashierId:packet.snapshot.cashierId,shiftId:packet.snapshot.shiftId,companyName:packet.snapshot.companyName,branchName:packet.snapshot.branchName,terminalName:packet.snapshot.terminalName,cashierName:packet.snapshot.cashierName};s.entries.push(entry);if(s.drafts[packet.snapshot.shiftId]?.operationId===input.operationId)delete s.drafts[packet.snapshot.shiftId];s.lastUtc=new Date(now).toISOString();return entry;
 });}
 async acknowledge(operationId:string,saleId:string,total:number):Promise<void>{await this.change(s=>{const e=s.entries.find(e=>e.input.operationId===operationId);if(!e||!uuid.test(saleId)||e.total!==total||e.saleId&&e.saleId!==saleId)throw Error('OFFLINE_ACK_INVALID');e.saleId=saleId;delete e.error;this.prune(s);});}
 async markError(operationId:string,code:string):Promise<void>{await this.change(s=>{const e=s.entries.find(e=>e.input.operationId===operationId);if(e&&!e.saleId)e.error=/^[A-Z0-9_]{1,80}$/.test(code)?code:'OFFLINE_SYNC_FAILED';});}
}
