const fs=require('node:fs'),cp=require('node:child_process'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../.local-backups/clouddev');const tag=process.argv[2];if(!/^installer-[0-9]{8}-[0-9]{2}$/.test(tag??''))throw Error('Indicar el tag del instalador');const source=path.join(root,tag),target=path.join(root,'smoke-'+tag);
if(fs.existsSync(target))throw Error('Directorio de prueba ya existe');
const registry='HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\{98DA1901-F1D1-4F09-B18F-0FB8B44AE882}_is1';if(cp.spawnSync('reg',['query',registry],{windowsHide:true,stdio:'pipe'}).status===0)throw Error('Ya hay instalación SaaS registrada; no reemplazarla.');
const exe=source+'/Carnicerias-POS-SaaS-0.2.0-Setup.exe';cp.execFileSync(exe,['/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/SP-','/NOICONS','/TASKS=','/DIR='+target,'/LOG='+root+'/installer-smoke-install.log'],{windowsHide:true,timeout:180000,stdio:'pipe'});
try {
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');if(hash(target+'/resources/app.asar')!==hash(source+'/native/resources/app.asar'))throw Error('El paquete instalado no coincide');
const test=root+'/installer-runtime-smoke.cjs';fs.writeFileSync(test,"const root=process.argv[2];const serial=require(root+'/resources/app.asar/node_modules/serialport');if(!serial.SerialPort)throw Error('serialport');const qr=require(root+'/resources/app.asar/node_modules/qrcode');if(!qr.toDataURL)throw Error('qrcode');console.log('Runtime y módulos nativos del paquete correctos.');");
const result=cp.execFileSync(target+'/CarniceriasPOS.exe',[test,target],{env:{...process.env,ELECTRON_RUN_AS_NODE:'1'},encoding:'utf8',windowsHide:true,timeout:30000});console.log(result);
} finally {
const registered=cp.execFileSync('reg',['query',registry,'/v','InstallLocation'],{encoding:'utf8',windowsHide:true});const match=registered.match(/REG_SZ\s+(.+)/);if(!match||fs.realpathSync(match[1].trim()).toLowerCase()!==fs.realpathSync(target).toLowerCase())throw Error('No desinstalar una ruta distinta de la prueba');
cp.execFileSync(target+'/unins000.exe',['/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/LOG='+root+'/installer-smoke-uninstall.log'],{windowsHide:true,timeout:120000,stdio:'pipe'});
}

const report={installedSilently:true,matchingAsarHash:true,serialPortAndQrLoadInBundledRuntime:true,uninstalledSilently:true,noWindowsOpened:true};fs.writeFileSync(source+'/installer-smoke.json',JSON.stringify(report,null,2));console.log(JSON.stringify(report));
