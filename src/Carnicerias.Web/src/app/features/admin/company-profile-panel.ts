import {DatePipe} from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component,inject,OnInit,signal } from '@angular/core';
import { FormBuilder,ReactiveFormsModule,Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CompanyProfile,CompanyProfileClient } from '../../core/company/company-profile-client';
type LogoKind='screen'|'print';
@Component({selector:'app-company-profile-panel',imports:[DatePipe,ReactiveFormsModule,RouterLink],
 templateUrl:'./company-profile-panel.html',styleUrl:'./company-profile-panel.scss'})
export class CompanyProfilePanel implements OnInit {
 private readonly client=inject(CompanyProfileClient);private readonly fb=inject(FormBuilder);
 protected readonly form=this.fb.nonNullable.group({companyName:['',[Validators.required,Validators.pattern(/\S/),Validators.maxLength(200)]],
 displayName:['',[Validators.required,Validators.pattern(/\S/),Validators.maxLength(200)]],address:['',Validators.maxLength(300)],
 phone:['',Validators.maxLength(40)],email:['',[Validators.email,Validators.maxLength(254)]],website:['',Validators.maxLength(300)]});
 protected readonly profile=signal<CompanyProfile|null>(null);protected readonly loading=signal(true);
 protected readonly saving=signal(false);protected readonly imageBusy=signal(false);
 protected readonly error=signal<string|null>(null);protected readonly success=signal<string|null>(null);
 protected readonly screenLogo=signal<string|null>(null);protected readonly printLogo=signal<string|null>(null);
 protected readonly dimensions=signal<{screen:string;print:string}>({screen:'',print:''});
 private readonly revisions={screen:0,print:0};
 ngOnInit():void{this.load();}
 protected load():void{
  if(this.saving())return;this.loading.set(true);this.error.set(null);
  this.client.load().subscribe({next:p=>{this.accept(p);this.loading.set(false);},error:()=>{this.loading.set(false);this.error.set('No se pudieron cargar los datos de empresa. Reintentá.');}});
 }
 protected save():void{
  if(this.form.invalid||!this.profile()||this.saving()||this.imageBusy()){this.form.markAllAsTouched();return;}
  const v=this.form.getRawValue(),nullable=(s:string)=>s.trim()||null;this.saving.set(true);this.error.set(null);this.success.set(null);
  this.client.save({...v,companyName:v.companyName.trim(),displayName:v.displayName.trim(),address:nullable(v.address),
   phone:nullable(v.phone),email:nullable(v.email),website:nullable(v.website),screenLogoDataUrl:this.screenLogo(),
   printLogoDataUrl:this.printLogo(),expectedUpdatedAtUtc:this.profile()!.updatedAtUtc}).subscribe({
   next:p=>{this.accept(p);this.saving.set(false);this.success.set('Datos y logos de empresa guardados.');},
   error:(e:HttpErrorResponse)=>{this.saving.set(false);this.error.set(e.status===409
    ?'La empresa fue modificada en otra sesión. Tus cambios siguen aquí; recargá los datos antes de guardar.'
    :e.status===400?'Revisá los datos y usá logos PNG válidos, de hasta 1 MB y 2048 × 2048 píxeles.':'No se pudo guardar la empresa. Intentá nuevamente.');}});
 }
 protected upload(event:Event,kind:LogoKind):void{
  const input=event.target as HTMLInputElement,file=input.files?.[0];input.value='';if(!file||this.saving()||this.imageBusy())return;
  this.error.set(null);this.success.set(null);
  if(file.type!=='image/png'||file.size>1024*1024){this.error.set('Elegí un archivo PNG de hasta 1 MB.');return;}
  const revision=++this.revisions[kind];this.imageBusy.set(true);const reader=new FileReader();
  reader.onerror=()=>{this.imageBusy.set(false);this.error.set('No se pudo leer el logo.');};
  reader.onload=()=>{const image=new Image();image.onerror=()=>{this.imageBusy.set(false);this.error.set('El archivo no contiene un PNG válido.');};
   image.onload=()=>{if(revision!==this.revisions[kind])return;this.imageBusy.set(false);
    if(image.naturalWidth>2048||image.naturalHeight>2048||image.naturalWidth===0||image.naturalHeight===0){this.error.set('El logo debe medir como máximo 2048 × 2048 píxeles.');return;}
    (kind==='screen'?this.screenLogo:this.printLogo).set(String(reader.result));
    this.dimensions.update(d=>({...d,[kind]:image.naturalWidth+' × '+image.naturalHeight+' px'}));};image.src=String(reader.result);};reader.readAsDataURL(file);
 }
 protected removeLogo(kind:LogoKind):void{this.revisions[kind]++;(kind==='screen'?this.screenLogo:this.printLogo).set(null);this.dimensions.update(d=>({...d,[kind]:''}));this.success.set(null);}
 private accept(p:CompanyProfile):void{this.profile.set(p);this.form.reset({companyName:p.companyName,displayName:p.displayName,
 address:p.address??'',phone:p.phone??'',email:p.email??'',website:p.website??''});this.screenLogo.set(p.screenLogoDataUrl);this.printLogo.set(p.printLogoDataUrl);
 for(const kind of ['screen','print'] as const){const url=kind==='screen'?p.screenLogoDataUrl:p.printLogoDataUrl;this.dimensions.update(d=>({...d,[kind]:''}));if(url){const image=new Image();image.onload=()=>{if((kind==='screen'?this.screenLogo():this.printLogo())===url)this.dimensions.update(d=>({...d,[kind]:image.naturalWidth+' × '+image.naturalHeight+' px'}));};image.src=url;}}}
}
