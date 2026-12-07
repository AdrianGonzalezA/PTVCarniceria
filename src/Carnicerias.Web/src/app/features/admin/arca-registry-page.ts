import {Component,ElementRef,inject,OnInit,signal,ViewChild} from '@angular/core';
import {HttpErrorResponse} from '@angular/common/http';
import {FormBuilder,ReactiveFormsModule,Validators} from '@angular/forms';
import {Router,RouterLink} from '@angular/router';
import {CompanyBrand} from '../../core/company/company-brand';
import {SessionClient,CurrentSession} from '../../core/session/session-client';
import {AdminArcaRegistryClient,ArcaRegistrySettings,RegistryProbeResult} from '../../core/admin/admin-arca-registry-client';
import {AdminAreaTabs} from './admin-area-tabs';
@Component({selector:'app-arca-registry-page',imports:[RouterLink,ReactiveFormsModule,CompanyBrand,AdminAreaTabs],
 templateUrl:'./arca-registry-page.html',styleUrls:['./admin-page.scss','./categories-page.scss','./arca-settings-page.scss']})
export class ArcaRegistryPage implements OnInit{
 private readonly client=inject(AdminArcaRegistryClient);private readonly sessions=inject(SessionClient);
 private readonly router=inject(Router);private readonly fb=inject(FormBuilder);
 @ViewChild('passwordInput')private passwordInput?:ElementRef<HTMLInputElement>;
 @ViewChild('fileInput')private fileInput?:ElementRef<HTMLInputElement>;
 protected readonly session=signal<CurrentSession|null>(null);protected readonly settings=signal<ArcaRegistrySettings|null>(null);
 protected readonly loading=signal(true);protected readonly saving=signal(false);protected readonly probing=signal(false);
 protected readonly file=signal<File|null>(null);protected readonly error=signal<string|null>(null);
 protected readonly notice=signal<string|null>(null);protected readonly probeResult=signal<RegistryProbeResult|null>(null);
 protected readonly testCuit=signal('');
 protected readonly form=this.fb.nonNullable.group({representedCuit:['',[Validators.required,Validators.pattern(/^\d{11}$/)]],enabled:[true]});
 ngOnInit():void{this.sessions.current().subscribe({next:s=>{if(!s.context?.permissions.includes('organization.manage')){void this.router.navigateByUrl('/');return;}this.session.set(s);this.reload();},error:()=>void this.router.navigateByUrl('/')});}
 protected reload():void{
  if(this.saving()||this.probing())return;this.loading.set(true);this.error.set(null);
  this.client.get().subscribe({next:s=>{this.accept(s);this.loading.set(false);},error:()=>{this.loading.set(false);this.error.set('No se pudo cargar la configuración de consulta. Reintentá.');}});
 }
 protected normalizeCuit(event:Event):void{const input=event.target as HTMLInputElement;const value=input.value.replace(/\D/g,'').slice(0,11);this.form.controls.representedCuit.setValue(value);input.value=value;}
 protected selectFile(event:Event):void{
  const input=event.target as HTMLInputElement,f=input.files?.item(0)??null;this.error.set(null);this.notice.set(null);
  if(f&&(f.size===0||f.size>1024*1024||!/[.](pfx|p12)$/i.test(f.name))){this.file.set(null);input.value='';this.error.set('Elegí un PFX o P12 de hasta 1 MB, con clave privada.');return;}
  this.file.set(f);this.probeResult.set(null);
 }
 protected async save():Promise<void>{
  if(this.form.invalid||this.saving()||this.probing()){this.form.markAllAsTouched();return;}
  const file=this.file();if(this.form.controls.enabled.value&&!file&&!this.settings()?.certificate){this.error.set('Cargá el PFX para habilitar la consulta real.');return;}
  this.saving.set(true);this.error.set(null);this.notice.set(null);this.probeResult.set(null);
  try{
   const certificate=file?{contentBase64:await this.readFile(file),password:this.passwordInput?.nativeElement.value||null}:{};
   this.client.save({...this.form.getRawValue(),expectedUpdatedAtUtc:this.settings()?.updatedAtUtc??null,...certificate}).subscribe({
    next:s=>{this.accept(s);this.clearSecret();this.file.set(null);if(this.fileInput)this.fileInput.nativeElement.value='';this.saving.set(false);this.notice.set(s.enabled?'Consulta real configurada. Usá Probar consulta para verificar la autorización.':'Consulta real desactivada. Se conserva la consulta de homologación.');},
    error:(e:HttpErrorResponse)=>{this.saving.set(false);this.clearSecret();this.error.set(this.message(e));}
   });
  }catch{this.saving.set(false);this.clearSecret();this.error.set('No se pudo leer el PFX. Volvé a seleccionarlo.');}
 }
 protected updateTestCuit(event:Event):void{this.testCuit.set((event.target as HTMLInputElement).value.replace(/\D/g,'').slice(0,11));}
 protected probe():void{
  if(this.probing()||this.saving()||!this.settings()?.enabled||this.form.dirty||this.file()||!/^\d{11}$/.test(this.testCuit()))return;
  this.probing.set(true);this.error.set(null);this.probeResult.set(null);this.notice.set(null);
  this.client.probe(this.testCuit()).subscribe({next:r=>{this.probing.set(false);this.probeResult.set(r);},error:(e:HttpErrorResponse)=>{this.probing.set(false);this.error.set(this.message(e));}});
 }
 protected expiry(value:string):string{return new Intl.DateTimeFormat('es-AR',{dateStyle:'long',timeZone:'America/Argentina/Buenos_Aires'}).format(new Date(value));}
 private accept(settings:ArcaRegistrySettings):void{this.settings.set(settings);this.form.reset({representedCuit:settings.representedCuit,enabled:settings.source==='none'?true:settings.enabled});if(!this.testCuit())this.testCuit.set(settings.representedCuit);}
 private clearSecret():void{if(this.passwordInput)this.passwordInput.nativeElement.value='';}
 private readFile(file:File):Promise<string>{return new Promise((resolve,reject)=>{const reader=new FileReader();reader.onload=()=>resolve(String(reader.result).split(',')[1]??'');reader.onerror=()=>reject(new Error('PFX_READ_FAILED'));reader.readAsDataURL(file);});}
 private message(e:HttpErrorResponse):string{
  const code=e.error?.error?.code;
  if(e.status===401||e.status===403)return 'La sesión no tiene permiso para configurar el padrón.';
  if(e.status===409)return 'La configuración cambió o falta habilitar un PFX válido. Recargá los datos y reintentá.';
  if(code==='REGISTRY_NOT_AUTHORIZED')return 'ARCA no autorizó este certificado para el padrón. Revisá la relación del servicio con el alias y el CUIT representado.';
  if(code==='REGISTRY_TICKET_IN_USE')return 'ARCA mantiene un acceso vigente de otra instancia. Reintentá más tarde.';
  if(code==='PFX_INVALID')return 'El PFX o su contraseña son incorrectos, falta la clave privada o no está vigente.';
  if(code==='REGISTRY_CERTIFICATE_REQUIRED')return 'Se necesita un PFX vigente y accesible para habilitar el padrón real.';
  if(e.status===413)return 'El PFX no puede superar 1 MB.';
  if(e.status===400)return 'Revisá el CUIT/CUIL representado y el CUIT de la prueba.';
  return 'No se pudo completar la consulta. Se conserva la configuración guardada; podés reintentar.';
 }
}
