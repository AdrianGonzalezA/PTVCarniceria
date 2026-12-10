import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AdminDetailDialog } from '../admin/admin-detail-dialog';
import { SaasAdminClient, SaasBranch, SaasOperatorSession, SaasTenant } from '../../core/saas/saas-admin-client';

@Component({selector:'app-saas-admin-page',imports:[ReactiveFormsModule,AdminDetailDialog,DatePipe],
  templateUrl:'./saas-admin-page.html',styleUrls:['../admin/admin-page.scss','../manufacturer/manufacturer-theme.scss','../manufacturer/manufacturer-page.scss','./saas-admin-page.scss']})
export class SaasAdminPage implements OnInit,OnDestroy {
  private readonly client=inject(SaasAdminClient);
  private readonly forms=inject(FormBuilder);
  private poll:ReturnType<typeof setTimeout>|null=null;
  private destroyed=false;
  private requestId='';
  protected readonly session=signal<SaasOperatorSession|null>(null);
  protected readonly checked=signal(false);
  protected readonly tenants=signal<readonly SaasTenant[]>([]);
  protected readonly busy=signal(false);
  protected readonly loading=signal(false);
  protected readonly createOpen=signal(false);
  protected readonly error=signal<string|null>(null);
  protected readonly message=signal<string|null>(null);
  protected readonly selected=signal<SaasTenant|null>(null);
  protected readonly branches=signal<readonly SaasBranch[]>([]);
  protected readonly structureLoading=signal(false);
  protected readonly loginForm=this.forms.nonNullable.group({credential:['',[Validators.required,Validators.maxLength(100)]],password:['',Validators.required]});
  protected readonly createForm=this.forms.nonNullable.group({
    issuerCuit:['',[Validators.required,Validators.pattern(/^[0-9]{2}-?[0-9]{8}-?[0-9]$/)]],
    name:['',[Validators.required,Validators.maxLength(200)]],code:['',[Validators.required,Validators.pattern(/^[A-Za-z0-9][A-Za-z0-9-]{0,38}[A-Za-z0-9]$/)]],
    adminUsername:['',[Validators.required,Validators.maxLength(100),Validators.pattern(/^[^@]+$/)]],
    adminEmail:['',[Validators.required,Validators.email,Validators.maxLength(320)]],adminPassword:['',[Validators.required,Validators.minLength(12),Validators.maxLength(1024)]]});
  ngOnInit():void {
    this.client.current().subscribe({next:session=>{this.session.set(session);this.checked.set(true);this.refresh();},error:()=>this.checked.set(true)});
  }
  ngOnDestroy():void {this.destroyed=true;this.stopPolling();}
  protected login():void {
    if(this.loginForm.invalid||this.busy())return;
    this.busy.set(true);this.error.set(null);const value=this.loginForm.getRawValue();
    this.client.login(value.credential,value.password).subscribe({next:session=>{this.session.set(session);this.loginForm.reset();this.busy.set(false);this.refresh();},
      error:()=>{this.error.set('No se pudo ingresar. Revisá el usuario de SuperAdmin, la contraseña y la conexión.');this.busy.set(false);}});
  }
  protected logout():void {
    if(this.busy())return;this.busy.set(true);
    this.client.logout().subscribe({next:()=>{this.session.set(null);this.tenants.set([]);this.selected.set(null);this.stopPolling();this.busy.set(false);},
      error:()=>{this.error.set('No se pudo cerrar la sesión.');this.busy.set(false);}});
  }
  protected refresh():void {
    if(this.loading()||!this.session())return;this.stopPolling();this.loading.set(true);
    this.client.tenants().subscribe({next:tenants=>{if(this.destroyed||!this.session())return;this.tenants.set(tenants);this.loading.set(false);
      if(tenants.some(t=>t.status==='pending'||t.status==='provisioning'))this.poll=setTimeout(()=>this.refresh(),2000);},
      error:(error:HttpErrorResponse)=>{this.loading.set(false);if(error.status===401)this.session.set(null);this.error.set('No se pudo actualizar el listado de empresas.');}});
  }
  protected openCreate():void {this.requestId=crypto.randomUUID();this.createForm.reset();this.error.set(null);this.message.set(null);this.createOpen.set(true);}
  protected closeCreate():void {if(!this.busy())this.createOpen.set(false);}
  protected create():void {
    if(this.createForm.invalid||this.busy()){this.createForm.markAllAsTouched();return;}
    this.busy.set(true);this.error.set(null);const value=this.createForm.getRawValue();
    this.client.create({...value,requestId:this.requestId,code:value.code.trim().toUpperCase(),issuerCuit:value.issuerCuit.replaceAll('-','')}).subscribe({
      next:()=>{this.busy.set(false);this.createOpen.set(false);this.createForm.reset();this.message.set('Alta registrada. El estado indicará cuándo la empresa esté lista.');this.refresh();},
      error:(error:HttpErrorResponse)=>{this.busy.set(false);this.error.set(error.status===409?'El CUIT o código ya está reservado. Revisá el listado antes de repetir el alta.':
        'No se pudo confirmar el alta. Revisá los datos y actualizá el listado antes de volver a intentar.');this.refresh();}});
  }
  protected retry(tenant:SaasTenant):void {
    if(!tenant.requestId||this.busy())return;this.busy.set(true);this.error.set(null);
    this.client.retry(tenant.requestId).subscribe({next:()=>{this.busy.set(false);this.message.set('Reintento solicitado sobre la misma empresa.');this.refresh();},
      error:()=>{this.busy.set(false);this.error.set('No se pudo solicitar el reintento. Actualizá el listado.');}});
  }
  protected inspect(tenant:SaasTenant):void {
    this.selected.set(tenant);this.branches.set([]);this.structureLoading.set(true);this.error.set(null);
    this.client.structure(tenant.tenantId).subscribe({next:branches=>{if(this.selected()?.tenantId!==tenant.tenantId)return;this.branches.set(branches);this.structureLoading.set(false);},
      error:()=>{this.structureLoading.set(false);this.error.set('No se pudo consultar la estructura de esta empresa.');}});
  }
  protected statusLabel(status:string):string {
    return ({pending:'Pendiente',provisioning:'Preparando',ready:'Lista',failed:'Error al preparar',unavailable:'No disponible'} as Record<string,string>)[status]??'No disponible';
  }
  private stopPolling():void {if(this.poll!==null){clearTimeout(this.poll);this.poll=null;}}
}
