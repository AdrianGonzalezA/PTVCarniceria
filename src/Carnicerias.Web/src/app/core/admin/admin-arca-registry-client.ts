import {HttpClient} from '@angular/common/http';
import {inject,Injectable} from '@angular/core';
import {ArcaCertificateStatus} from './admin-arca-client';
export interface ArcaRegistrySettings{
 readonly companyId:string;readonly source:'none'|'database';readonly representedCuit:string;
 readonly enabled:boolean;readonly environment:'production';readonly updatedAtUtc:string|null;
 readonly certificate:ArcaCertificateStatus|null;
}
export interface RegistryProbeResult{readonly environment:'production';readonly authenticated:boolean;readonly found:boolean;
 readonly name:string|null;readonly address:string|null;readonly taxStatus:string|null;readonly notice:string|null;}
@Injectable({providedIn:'root'})
export class AdminArcaRegistryClient{
 private readonly http=inject(HttpClient);private readonly endpoint='/api/admin/arca-registry-settings';
 get(){return this.http.get<ArcaRegistrySettings>(this.endpoint,{withCredentials:true});}
 save(request:{representedCuit:string;enabled:boolean;expectedUpdatedAtUtc:string|null;contentBase64?:string;password?:string|null}){
  return this.http.put<ArcaRegistrySettings>(this.endpoint,request,{withCredentials:true});
 }
 probe(cuit:string){return this.http.post<RegistryProbeResult>(this.endpoint+'/probe',{cuit},{withCredentials:true});}
}
