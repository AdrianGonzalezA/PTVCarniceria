import path from 'node:path';import {pathToFileURL} from 'node:url';import {readFile} from 'node:fs/promises';
import {BrowserWindow,ipcMain,safeStorage} from 'electron';
import {ProtectedInstallationStore} from './installation-store';import {claimActivation} from './activation-transport';
import {parseActivationInput,type ActivatedInstallation} from './activation-contract';
export async function configureInstallation(userData:string):Promise<ActivatedInstallation|undefined>{
 const store=new ProtectedInstallationStore(userData,safeStorage);const existing=await store.load();if(existing)return existing;
 const page=pathToFileURL(path.join(__dirname,'..','activation','index.html')).toString();
 let defaults:unknown={server:'',fingerprint:''};
 try{defaults=JSON.parse(await readFile(path.join(__dirname,'..','bootstrap-server.json'),'utf8')) as unknown;}catch(error){if((error as NodeJS.ErrnoException).code!=='ENOENT')throw error;}
 const pending=await store.resume();defaults={...(defaults as object),hasPending:!!pending,...(pending?{server:pending.input.server,fingerprint:pending.input.fingerprint??''}:{})};
 const win=new BrowserWindow({title:'Configurar Carnicerías POS SaaS',width:680,height:650,minWidth:440,minHeight:540,autoHideMenuBar:true,show:false,
 webPreferences:{preload:path.join(__dirname,'activation-preload.js'),sandbox:true,contextIsolation:true,nodeIntegration:false,webSecurity:true}});
 win.webContents.on('will-navigate',event=>event.preventDefault());win.webContents.setWindowOpenHandler(()=>({action:'deny'}));
 win.once('ready-to-show',()=>win.show());let busy=false;
 return new Promise((resolve,reject)=>{
  let settled=false;function finish(value:ActivatedInstallation|undefined){if(settled)return;settled=true;resolve(value);if(!win.isDestroyed())win.destroy();}
  const trusted=(event:Electron.IpcMainInvokeEvent)=>event.sender.id===win.webContents.id&&event.senderFrame===win.webContents.mainFrame&&event.senderFrame.url===page;
  ipcMain.handle('pos-activation:defaults',event=>{if(!trusted(event))throw Error('Acceso rechazado.');return defaults;});
  ipcMain.handle('pos-activation:activate',async(event,value:unknown)=>{
   if(!trusted(event)||busy)return {ok:false,message:'Esperá a que termine el intento actual.'};busy=true;
   try{
    const pending=value===null ? await store.resume() : await store.pending(parseActivationInput(value));
    if(!pending)throw Error('No hay activación pendiente.');const input=pending.input;const identity=await claimActivation(pending);
    const result={identity,config:{apiOrigin:input.server,companyCode:input.companyCode,...(input.fingerprint?{trustedCertificateSha256:input.fingerprint}:{})}};
    await store.complete(result);setTimeout(()=>finish(result),100);return {ok:true};
   }catch(error){return {ok:false,message:error instanceof Error?error.message:'No se pudo activar. Podés reintentar.'};}
   finally{busy=false;}
  });
  win.on('closed',()=>{ipcMain.removeHandler('pos-activation:defaults');ipcMain.removeHandler('pos-activation:activate');finish(undefined);});
  void win.loadURL(page).catch(error=>{reject(error);if(!win.isDestroyed())win.destroy();});
 });
}
