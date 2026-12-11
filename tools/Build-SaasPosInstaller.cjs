// Build-only tool. Writes exclusively isolated SaaS artifacts; never changes installed profiles.
const fs=require('node:fs/promises'),path=require('node:path'),cp=require('node:child_process'),crypto=require('node:crypto');
const {pathToFileURL}=require('node:url');
const root=path.resolve(__dirname,'..'),pos=path.join(root,'src','Carnicerias.Pos');
function run(file,args,cwd=root){cp.execFileSync(file,args,{cwd,windowsHide:true,stdio:'inherit'});}
(async()=>{
 if(process.platform!=='win32'||process.arch!=='x64')throw Error('Build Windows x64 requerido.');
 const branch=cp.execFileSync('git',['branch','--show-current'],{cwd:root,encoding:'utf8',windowsHide:true}).trim();if(branch!=='feature/ArquitecturaNubeSASS')throw Error('Usar feature SaaS.');
 const tag=process.argv[2];if(!tag||!/^installer-[0-9]{8}-[0-9]{2}$/.test(tag))throw Error('Uso: node tools/Build-SaasPosInstaller.cjs installer-YYYYMMDD-NN');
 const base=path.join(root,'.local-backups','clouddev'),output=path.join(base,tag);await fs.mkdir(output);
 const app=path.join(output,'application');await fs.mkdir(app);const native=path.join(output,'native');
 run(process.execPath,[path.join(pos,'node_modules','typescript','bin','tsc'),'--project',path.join(pos,'tsconfig.build.json'),'--outDir',path.join(app,'dist')]);
 run(process.execPath,[path.join(root,'src','Carnicerias.Web','node_modules','@angular','cli','bin','ng.js'),'build','--configuration=production','--output-path='+path.join(output,'web-build')],path.join(root,'src','Carnicerias.Web'));
 await fs.cp(path.join(output,'web-build','browser'),path.join(app,'web'),{recursive:true});await fs.cp(path.join(pos,'activation'),path.join(app,'activation'),{recursive:true});
 const original=JSON.parse(await fs.readFile(path.join(pos,'package.json'),'utf8'));const lock=JSON.parse(await fs.readFile(path.join(pos,'package-lock.json'),'utf8'));
 await fs.writeFile(path.join(app,'package.json'),JSON.stringify({name:'carnicerias-pos-saas',productName:'Carnicerías POS SaaS',version:'0.2.0',main:'dist/main.js',dependencies:original.dependencies}));
 // The exact installed production dependency graph is pinned by the existing lockfile. No install/prune in shared node_modules.
 for(const [relative,entry] of Object.entries(lock.packages))if(relative.startsWith('node_modules/')&&!entry.dev){
  const source=path.join(pos,relative),target=path.join(app,relative);await fs.mkdir(path.dirname(target),{recursive:true});
  await fs.cp(source,target,{recursive:true,filter:sourcePath=>!path.relative(source,sourcePath).split(path.sep).some(part=>['node_modules','tests','test'].includes(part))&&!sourcePath.endsWith('.map')});
 }
 let bootstrap={server:'',fingerprint:''};try{const lab=JSON.parse(await fs.readFile(path.join(base,'torito-pos-config.json'),'utf8'));bootstrap={server:lab.apiOrigin,fingerprint:lab.trustedCertificateSha256};}catch(e){if(e.code!=='ENOENT')throw e;}
 await fs.writeFile(path.join(app,'bootstrap-server.json'),JSON.stringify(bootstrap));
 await fs.cp(path.join(pos,'node_modules','electron','dist'),native,{recursive:true});await fs.rename(path.join(native,'electron.exe'),path.join(native,'CarniceriasPOS.exe'));
 const asar=await import(pathToFileURL(require.resolve('@electron/asar',{paths:[pos]})).toString());
 await asar.createPackageWithOptions(app,path.join(native,'resources','app.asar'),{unpack:'**/*.node'});
 const paths=asar.listPackage(path.join(native,'resources','app.asar')).map(p=>p.split(path.sep).join('/'));
 for(const required of ['/dist/main.js','/dist/activation-preload.js','/web/index.html','/activation/index.html','/node_modules/serialport/package.json'])if(!paths.includes(required))throw Error('Falta archivo del paquete: '+required);
 if(paths.some(p=>p.includes('/.secrets/')||p.includes('/tests/')||p.includes('/node_modules/vitest/')))throw Error('Contenido no distribuible en paquete.');
 const compiler=path.join(base,'installer-toolchain','compiler','ISCC.exe');await fs.access(compiler);
 run(compiler,['/Qp','/DAppSource='+native,'/DInstallerOutput='+output,path.join(pos,'installer','setup.iss')]);
 const filename='Carnicerias-POS-SaaS-0.2.0-Setup.exe';const bytes=await fs.readFile(path.join(output,filename));
 const manifest={filename,sha256:crypto.createHash('sha256').update(bytes).digest('hex'),bytes:bytes.length,version:'0.2.0',electron:original.devDependencies.electron,architecture:'win32-x64',signed:false,serverDefault:bootstrap.server,includesCredentials:false};
 await fs.writeFile(path.join(output,'manifest.json'),JSON.stringify(manifest,null,2));console.log(JSON.stringify({output,...manifest}));
})().catch(error=>{console.error(error.message);process.exitCode=1;});
