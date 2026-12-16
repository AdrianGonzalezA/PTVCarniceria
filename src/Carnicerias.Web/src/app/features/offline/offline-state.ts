import {Injectable,signal} from '@angular/core';
export interface OfflineProduct {id:string;code:string;name:string;unit:string;saleMode:number;price:number;codes?:string[];}
export interface OfflineCart {operationId:string;cash:number;documentType:'electronicInvoice'|'nonFiscalTicket';lines:{productId:string;quantity:number;weighingToken?:string}[];}
export interface LocalOfflineSale {input:OfflineCart&{occurredAtUtc:string};sequence:number;total:number;change:number;cashierId:string;companyName:string;branchName:string;terminalName:string;cashierName:string;saleId?:string;error?:string;lines:{code:string;name:string;unit:string;quantity:number;unitPrice:number;lineTotal:number}[];}
export interface OfflineStatus {supported:boolean;connection:'online'|'offline'|'blocked'|'checking';available:boolean;pending:number;error?:string;snapshot?:{id:string;companyId:string;branchId:string;terminalId:string;cashierId:string;companyName:string;branchName:string;terminalName:string;cashierName:string;expiresAtUtc:string;maximumSale:number;manualWeightsAllowed?:boolean;products:OfflineProduct[]};entries:LocalOfflineSale[];draft?:OfflineCart;}
export interface OfflineBridge {offlineWeigh?(productId:string):Promise<{quantity:number;weighingToken:string}>;offlineStatus?():Promise<OfflineStatus>;offlineSync?():Promise<OfflineStatus>;offlineSaveDraft?(input:OfflineCart):Promise<void>;offlineCommit?(input:OfflineCart):Promise<LocalOfflineSale>;}
const empty:OfflineStatus={supported:false,connection:'checking',available:false,pending:0,entries:[]};
@Injectable({providedIn:'root'})
export class OfflineState {
 readonly status=signal<OfflineStatus>(empty);
 bridge():OfflineBridge|undefined{return typeof window==='undefined'?undefined:(window as Window&{carnicerias?:OfflineBridge}).carnicerias;}
 async refresh():Promise<void>{try{this.status.set(await this.bridge()?.offlineStatus?.()??empty);}catch{this.status.set({...empty,supported:true,connection:'blocked',error:'OFFLINE_STORAGE_ERROR'});}}
 async sync():Promise<void>{try{this.status.set(await this.bridge()?.offlineSync?.()??empty);}catch{await this.refresh();}}
 async commit(input:OfflineCart):Promise<LocalOfflineSale>{const bridge=this.bridge();if(!bridge?.offlineCommit)throw Error('OFFLINE_NOT_CONFIGURED');const result=await bridge.offlineCommit(input);await this.refresh();return result;}
}
