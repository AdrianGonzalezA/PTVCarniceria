# Usuario-only lab operation, after public HTTPS has been verified externally.
import pathlib,os,secrets,subprocess,json,ssl,urllib.request,time
root=pathlib.Path('/home/usuario/carnicerias-saas-dev');assert os.getuid()==1000 and (root/'.project').read_text().strip()=='carnicerias-saas-dev'
origin='https://clover-sandbox.rinformaticos.com.ar';container='carnicerias-saas-dev-api'
metadata=json.loads(subprocess.check_output(['docker','inspect',container],text=True))[0]
assert metadata['Config']['Labels']['com.docker.compose.project']=='carnicerias-saas-dev' and metadata['Config']['Labels']['com.docker.compose.service']=='api' and metadata['State']['Running']
response=subprocess.run(['curl','--fail','--silent','--show-error','--noproxy','*','--resolve','clover-sandbox.rinformaticos.com.ar:443:127.0.0.1',origin+'/clover/status'],capture_output=True,text=True,check=True,timeout=20)
assert json.loads(response.stdout)['ingress']=='linux-nginx'
config=root/'.secrets/aspnet/Clover__TenantPublicOrigin';assert not config.is_symlink();old=config.read_text();assert old in ['https://clover-sandbox.nuestromundo.ar',origin]
ctx=ssl.create_default_context(cafile=str(root/'.secrets/tls.crt'))
def write(value):
 temp=config.parent/('.clover-origin-'+secrets.token_hex(8));fd=os.open(temp,os.O_CREAT|os.O_EXCL|os.O_WRONLY,0o400)
 with os.fdopen(fd,'w') as stream:stream.write(value)
 os.replace(temp,config)
def restart():subprocess.run(['docker','restart','--time','15',container],check=True,capture_output=True,text=True,timeout=45)
def healthy():
 try:
  for code in ['TORITO','PILOTO']:
   with urllib.request.urlopen('https://10.10.0.7:18444/tenants/'+code+'/api/health/ready',context=ctx,timeout=3) as r:
    if json.load(r)['tenant']!=code:return False
  return True
 except Exception:return False
def wait():
 until=time.monotonic()+60
 while time.monotonic()<until:
  if healthy():return
  time.sleep(.5)
 raise RuntimeError('API readiness timeout')
if old!=origin:
 write(origin)
 try:restart();wait()
 except Exception:
  write(old);restart();wait();raise SystemExit('No se aplicó el origen nuevo; anterior restaurado y API ready')
else:wait()
current=json.loads(subprocess.check_output(['docker','inspect',container],text=True))[0];assert current['Id']==metadata['Id']
print(json.dumps({'origin':origin,'apiReady':True,'existingContainerPreserved':True,'otherServicesRestarted':False}))
