import pathlib,json,ssl,urllib.request,urllib.error,http.cookiejar,subprocess
root=pathlib.Path("/home/usuario/carnicerias-saas-dev")
private=root/".secrets"
installation=json.loads((private/"installation.json").read_text())
ctx=ssl.create_default_context(cafile=str(private/"tls.crt"))
base="https://10.10.0.7:18444"
def client():
 return urllib.request.build_opener(urllib.request.HTTPSHandler(context=ctx),urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
def call(opener,path,method="GET",data=None,headers=None,expected=200):
 body=None if data is None else json.dumps(data).encode()
 request=urllib.request.Request(base+path,data=body,method=method,headers={"Content-Type":"application/json",**(headers or {})})
 try:
  with opener.open(request,timeout=30) as r: code=r.status; content=r.read()
 except urllib.error.HTTPError as e: code=e.code;content=e.read()
 assert code==expected,(method,path,code)
 return json.loads(content) if content and not path=="/" else content

import concurrent.futures,hashlib,os,platform,secrets,time,uuid
assert platform.node()=='RI-VM' and (root/'.project').read_text().strip()=='carnicerias-saas-dev'
fixture_path=private/'saas-pilot-test.json'
def save(data):
 temporary=private/('.saas-pilot-'+uuid.uuid4().hex+'.json')
 fd=os.open(temporary,os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o600)
 with os.fdopen(fd,'w') as stream:json.dump(data,stream)
 os.replace(temporary,fixture_path)
def fixture():
 if fixture_path.exists():return json.loads(fixture_path.read_text())
 data={'request':{'requestId':str(uuid.uuid4()),'name':'Empresa Piloto SaaS','code':'PILOTO','issuerCuit':'20000000001','adminUsername':'admin','adminEmail':'admin@piloto.example.test','adminPassword':secrets.token_urlsafe(24)}}
 save(data);return data
def cookies(opener):return next(h.cookiejar for h in opener.handlers if isinstance(h,urllib.request.HTTPCookieProcessor))
def token(opener,name,path):return next(c.value for c in cookies(opener) if c.name==name and c.path==path)
def operator():
 opener=client();call(opener,'/superadmin/api/sessions','POST',{'credential':'superadmin','password':(private/'saas_operator_password').read_text()});return opener
def sql(text,database='carnicerias_saas_dev',role='postgres',ok=True):
 process=subprocess.run(['docker','exec','-i','carnicerias-saas-dev-db','psql','-U',role,'-d',database,'-qAt','-v','ON_ERROR_STOP=1'],input=text,text=True,capture_output=True)
 assert (process.returncode==0)==ok,'Resultado SQL inesperado';return process.stdout.strip()
def job(data):return json.loads(sql("SELECT jsonb_build_object('status',\"Status\",'error',\"ErrorCode\",'attempts',\"Attempts\") FROM saas_operator.tenant_provisioning_jobs WHERE \"RequestId\"='"+data['request']['requestId']+"';"))
def names(data):
 identity=uuid.UUID(data['tenantId']).hex
 return 'carnicerias_t_'+identity,'ct_'+identity+'_owner','ct_'+identity+'_app'
def enqueue():
 data=fixture();op=operator();request=data['request']
 call(client(),'/superadmin/api/tenants',expected=401)
 business=client();call(business,'/api/sessions','POST',{'companyCode':'TORITO','credential':'admin','password':(private/'admin_password').read_text()})
 business_token=token(business,'carnicerias.session','/api');op_token=token(op,'carnicerias.saas.operator','/superadmin/api')
 call(client(),'/superadmin/api/tenants',headers={'Cookie':'carnicerias.saas.operator='+business_token},expected=401)
 call(client(),'/api/sessions/current',headers={'Cookie':'carnicerias.session='+op_token},expected=401)
 call(op,'/superadmin/api/tenants','POST',{**request,'requestId':str(uuid.uuid4()),'code':'../OTHER'},expected=400)
 call(op,'/superadmin/api/tenants','POST',{**request,'requestId':str(uuid.uuid4()),'code':'TORITO'},expected=409)
 headers={'Cookie':'carnicerias.saas.operator='+op_token}
 with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
  answers=list(pool.map(lambda _:call(client(),'/superadmin/api/tenants','POST',request,headers=headers,expected=202),range(2)))
 assert answers[0]['tenantId']==answers[1]['tenantId']
 data.update({'tenantId':answers[0]['tenantId'],'companyId':answers[0]['companyId']});save(data)
 call(op,'/superadmin/api/tenants','POST',{**request,'adminPassword':'a-different-password-123'},expected=409)
 call(op,'/superadmin/api/tenants','POST',{**request,'requestId':str(uuid.uuid4())},expected=409)
 assert job(data)['status'] in ('pending','ready')
 assert sql("SELECT count(*) FROM saas_operator.tenant_provisioning_jobs WHERE \"Code\"='PILOTO'")=='1'
 assert sql("SELECT has_table_privilege('carnicerias_saas_app','saas_operator.operator_users','SELECT') OR has_table_privilege('carnicerias_saas_app','saas_operator.operator_sessions','SELECT') OR has_table_privilege('carnicerias_saas_app','saas_operator.tenant_provisioning_jobs','SELECT')")=='f'
 call(business,'/api/sessions/current','DELETE',expected=204);call(op,'/superadmin/api/sessions/current','DELETE',expected=204)
 print(json.dumps({'queued':True,'concurrentIdempotency':True,'identityConflictBeforeDdl':True,'operatorBusinessSessionsSeparated':True,'tenantCannotReadOperatorHashes':True,'tenant':'PILOTO'}))

def worker_command(name,fault=None):
 image=next(line.split('=',1)[1] for line in (root/'application.env').read_text().splitlines() if line.startswith('CARNICERIAS_BOOTSTRAP_IMAGE='))
 args=['docker','run','--rm','--name',name,'--label','carnicerias.saas.check=true','--user','1000:1000','--network','carnicerias-saas-dev-net','--cpus','0.5','--memory','512m','--memory-swap','512m','--pids-limit','128','--cap-drop','ALL','--security-opt','no-new-privileges:true','--read-only','--tmpfs','/tmp:rw,nosuid,noexec,size=128m,mode=1777',
  '-v',str(private/'provisioner_connection')+':/run/secrets/provisioner_connection:ro','-v',str(private/'provisioner-tenants')+':/provisioning','-v',str(private/'tenant-resources')+':/resources','-v',str(private/'tenant-keys')+':/tenant-keys','-e','CARNICERIAS_SAAS_PROVISIONER_CONNECTION_FILE=/run/secrets/provisioner_connection']
 if fault:args+=['-e','CARNICERIAS_SAAS_LAB_HALT_AFTER_DATABASE='+fault]
 return args+[image,'run-saas-provisioner','--once']
def run_worker(name,fault=None):
 result=subprocess.run(worker_command(name,fault),text=True,capture_output=True,timeout=180)
 assert result.returncode==0,'El worker no completó su ejecución: '+result.stdout[-500:]+result.stderr[-500:]
def recover():
 data=fixture()
 if data.get('recoveryVerified'):
  print(json.dumps({'recoveryAlreadyVerified':True}));return
 assert job(data)['status']=='pending','La recuperación requiere la solicitud pendiente original'
 database,owner,runtime=names(data);identity=uuid.UUID(data['tenantId']).hex
 passwords=private/'provisioner-tenants'/identity
 run_worker('carnicerias-saas-dev-check-fault',data['request']['requestId'])
 assert job(data)['status']=='failed' and job(data)['error']=='LAB_AFTER_DATABASE',job(data)
 signature=sql("SELECT oid::text||'|'||pg_get_userbyid(datdba)||'|'||datallowconn::text||'|'||coalesce(shobj_description(oid,'pg_database'),'') FROM pg_database WHERE datname='"+database+"'")
 assert signature.split('|')[1]==owner and signature.split('|')[2]=='false' and signature.endswith('|')
 sql('SELECT 1',database,role='carnicerias_saas_app',ok=False)
 secret_hash=hashlib.sha256((passwords/'owner.password').read_bytes()+(passwords/'runtime.password').read_bytes()).hexdigest()
 # Inject an owned probe into public after assigning a private ACL; recovery must refuse to adopt it.
 sql('REVOKE ALL ON DATABASE '+database+' FROM PUBLIC; GRANT CONNECT ON DATABASE '+database+' TO '+owner+'; ALTER DATABASE '+database+' ALLOW_CONNECTIONS true;')
 sql('SELECT 1',database,role='carnicerias_saas_app',ok=False)
 probe='codex-saas-probe:'+data['request']['requestId']
 sql("CREATE TABLE public.saas_provisioning_probe(value integer); INSERT INTO public.saas_provisioning_probe VALUES(1); COMMENT ON TABLE public.saas_provisioning_probe IS '"+probe+"';",database,owner)
 op=operator();retry='/superadmin/api/tenants/'+data['request']['requestId']+'/retry'
 call(op,retry,'POST',{},expected=202);run_worker('carnicerias-saas-dev-check-probe')
 assert job(data)['status']=='failed'
 assert sql('SELECT count(*) FROM public.saas_provisioning_probe',database,owner)=='1'
 assert sql("SELECT coalesce(shobj_description(oid,'pg_database'),'') FROM pg_database WHERE datname='"+database+"'")==''
 # Remove only the exact test table whose ownership marker was just verified; never drop a database.
 assert sql("SELECT obj_description('public.saas_provisioning_probe'::regclass,'pg_class')",database,owner)==probe
 sql('DROP TABLE public.saas_provisioning_probe;',database,owner)
 call(op,retry,'POST',{},expected=202)
 with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
  list(pool.map(run_worker,['carnicerias-saas-dev-check-one','carnicerias-saas-dev-check-two']))
 assert job(data)['status']=='ready',job(data)
 assert sql("SELECT oid::text||'|'||pg_get_userbyid(datdba) FROM pg_database WHERE datname='"+database+"'")=='|'.join(signature.split('|')[:2])
 assert secret_hash==hashlib.sha256((passwords/'owner.password').read_bytes()+(passwords/'runtime.password').read_bytes()).hexdigest()
 assert sql('SELECT (SELECT count(*) FROM platform_access.branches)::text||\'|\'||(SELECT count(*) FROM platform_access.pos_terminals)::text',database,owner)=='0|0'
 assert sql("SELECT count(*) FROM pg_database WHERE datname='"+database+"'")=='1'
 sql('SELECT 1',database,role='carnicerias_saas_app',ok=False)
 sql('SELECT 1','carnicerias_saas_dev',role=runtime,ok=False)
 assert call(client(),'/tenants/PILOTO/api/health/ready')['tenant']=='PILOTO'
 data['recoveryVerified']=True;save(data)
 call(op,'/superadmin/api/sessions/current','DELETE',expected=204)
 print(json.dumps({'interruptionAfterCreateRecovered':True,'closedDatabaseBeforeAcl':True,'publicProbePreservedAndNotAdopted':True,'sameDatabaseAndSecretsAfterRetry':True,'twoWorkersSingleTenant':True,'initialBranches':0,'initialTerminals':0,'crossDatabaseConnectDenied':True}))

def raw(path,expected=200):
 try:
  with urllib.request.urlopen(base+path,context=ctx,timeout=30) as response:status=response.status;body=response.read();content=response.headers.get('Content-Type','')
 except urllib.error.HTTPError as error:status=error.code;body=error.read();content=error.headers.get('Content-Type','')
 assert status==expected,(path,status);return body,content
def verify():
 import re
 data=fixture();assert data.get('recoveryVerified')
 if data.get('verified'):
  assert call(client(),'/tenants/PILOTO/api/health/ready')['tenant']=='PILOTO';print(json.dumps({'alreadyVerified':True}));return
 op=operator();prefix='/tenants/PILOTO';password=data['request']['adminPassword']
 if not data.get('terminals'):assert call(op,'/superadmin/api/tenants/'+data['tenantId']+'/structure')==[]
 admin=client();login={'companyCode':'PILOTO','credential':'admin','password':password}
 session=call(admin,prefix+'/api/sessions','POST',login);user_id=session['userId']
 if not data.get('terminals'):
  assert call(admin,prefix+'/api/operational-contexts')==[]
  setup=call(admin,prefix+'/api/company-setup');assert setup['canCreateFirstBranch'] and setup['companyId']==data['companyId']
  brand=call(client(),prefix+'/api/company-site');assert brand['code']=='PILOTO' and brand['branding']['displayName']=='Empresa Piloto SaaS'
  assert 'issuerCuit' not in json.dumps(brand)
  first=call(admin,prefix+'/api/company-setup/branches','POST',{'name':'Centro'},expected=201)
  call(admin,prefix+'/api/company-setup/branches','POST',{'name':'Otra'},expected=409)
  call(admin,prefix+'/api/sessions/current/context','PUT',{'companyId':data['companyId'],'branchId':first['branchId']})
  company=data['companyId'];organization=prefix+'/api/admin/companies/'+company
  second=call(admin,organization+'/branches','POST',{'name':'Norte'},expected=201)
  data['terminals']=[]
  for branch_id in (first['branchId'],second['id']):
   terminal=call(admin,organization+'/branches/'+branch_id+'/terminals','POST',{'name':'Caja 1'},expected=201)
   data['terminals'].append({'terminalId':terminal['id'],'credential':terminal['credential'],'branchId':branch_id})
  save(data)
 else:
  call(admin,prefix+'/api/sessions/current/context','PUT',{'companyId':data['companyId'],'branchId':data['terminals'][0]['branchId']})
 structure=call(op,'/superadmin/api/tenants/'+data['tenantId']+'/structure')
 assert len(structure)==2 and all(len(branch['terminals'])==1 for branch in structure)
 assert 'credential' not in json.dumps(structure).lower() and 'hash' not in json.dumps(structure).lower()
 new_cookie=token(admin,'carnicerias.session',prefix+'/api')
 call(client(),'/tenants/TORITO/api/sessions/current',headers={'Cookie':'carnicerias.session='+new_cookie},expected=401)
 old=client();call(old,'/tenants/TORITO/api/sessions','POST',{'companyCode':'TORITO','credential':'admin','password':(private/'admin_password').read_text()})
 old_cookie=token(old,'carnicerias.session','/tenants/TORITO/api')
 call(client(),prefix+'/api/sessions/current',headers={'Cookie':'carnicerias.session='+old_cookie},expected=401)
 call(client(),prefix+'/api/pos-terminals/current',headers={'X-Pos-Terminal-Credential':installation['terminals'][0]['credential']},expected=401)
 for terminal in data['terminals']:
  headers={'X-Pos-Terminal-Credential':terminal['credential']}
  assert call(client(),prefix+'/api/pos-terminals/current',headers=headers)['branchId']==terminal['branchId']
  call(client(),'/tenants/TORITO/api/pos-terminals/current',headers=headers,expected=401)
 call(admin,'/superadmin/api/tenants',expected=401)
 op_cookie=token(op,'carnicerias.saas.operator','/superadmin/api')
 call(client(),prefix+'/api/company-setup',headers={'Cookie':'carnicerias.session='+op_cookie},expected=403)
 html,_=raw('/empresas/PILOTO/admin/organization');assert b'<base href="/empresas/PILOTO/">' in html
 script=re.search(rb'<script src="([^"]+)"',html);assert script
 _,content=raw('/empresas/PILOTO/'+script.group(1).decode());assert 'javascript' in content
 raw('/empresas/NOEXISTE/',404);raw('/empresas/PILOTO/superadmin',404)
 probe_html,_=raw('/empresas/PILOTO/../../.secrets/owner_connection')
 assert b'<app-root' in probe_html and b'Password=' not in probe_html and b'carnicerias_saas_owner' not in probe_html
 operator_html,_=raw('/superadmin');assert b'<base href="/">' in operator_html or b'<base href="/"/>' in operator_html
 # Technical unavailability of one tenant must not masquerade as ready or affect another tenant.
 sql("UPDATE saas_control.tenant_directory SET \"Status\"='unavailable' WHERE \"TenantId\"='"+data['tenantId']+"' AND \"Code\"='PILOTO'")
 try:
  assert next(t for t in call(op,'/superadmin/api/tenants') if t['tenantId']==data['tenantId'])['status']=='unavailable'
  call(client(),prefix+'/api/health/ready',expected=503)
  assert call(client(),'/tenants/TORITO/api/health/ready')['status']=='ready'
 finally:sql("UPDATE saas_control.tenant_directory SET \"Status\"='ready' WHERE \"TenantId\"='"+data['tenantId']+"' AND \"Code\"='PILOTO'")
 # Resume the same published installation after its administrator has changed the initial password.
 data['adminPasswordCurrent']=secrets.token_urlsafe(24);save(data)
 call(admin,prefix+'/api/users/'+user_id+'/password','PUT',{'password':data['adminPasswordCurrent']},expected=204)
 call(client(),prefix+'/api/sessions','POST',login,expected=401)
 call(op,'/superadmin/api/tenants','POST',data['request'],expected=202)
 call(op,'/superadmin/api/tenants/'+data['request']['requestId']+'/retry','POST',{},expected=409)
 sql("UPDATE saas_operator.tenant_provisioning_jobs SET \"Status\"='provisioning' WHERE \"RequestId\"='"+data['request']['requestId']+"' AND \"Status\"='ready'")
 run_worker('carnicerias-saas-dev-check-resume')
 assert job(data)['status']=='ready'
 renewed=client();call(renewed,prefix+'/api/sessions','POST',{**login,'password':data['adminPasswordCurrent']})
 call(client(),prefix+'/api/sessions','POST',login,expected=401)
 assert len(call(op,'/superadmin/api/tenants/'+data['tenantId']+'/structure'))==2
 database,owner,runtime=names(data)
 assert sql('SELECT (SELECT count(*) FROM platform_access.branches)::text||\'|\'||(SELECT count(*) FROM platform_access.pos_terminals)::text',database,owner)=='2|2'
 assert sql('SELECT count(*) FROM pos_sales.confirmed_sales',database,owner)=='0'
 assert sql("SELECT rolcreatedb OR rolcreaterole OR rolsuper OR rolbypassrls FROM pg_roles WHERE rolname='"+runtime+"'")=='f'
 data['verified']=True;save(data)
 for opener,path in ((admin,prefix+'/api/sessions/current'),(renewed,prefix+'/api/sessions/current'),(old,'/tenants/TORITO/api/sessions/current'),(op,'/superadmin/api/sessions/current')):
  # Changing the password may already have revoked the original company session.
  if opener is admin:continue
  call(opener,path,'DELETE',expected=204)
 result={'companyAdministratorCreatedBranches':2,'companyAdministratorCreatedTerminals':2,'superadminStructureReadOnly':True,
  'realCrossTenantSessionsAndTerminalCredentialsRejected':True,'micrositeHtmlAndAssets':True,'operatorPortalSeparate':True,
  'tenantUnavailableDoesNotAffectTorito':True,'adminPasswordAndBranchesPreservedOnResume':True,'runtimeNoDdl':True,'salesCreatedForVerification':0}
 (root/'saas-superadmin-verification.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))

def finish():
 import datetime,tarfile
 data=fixture();assert data.get('verified')
 database,owner,runtime=names(data)
 assert job(data)['status']=='ready'
 worker=json.loads(subprocess.check_output(['docker','inspect','carnicerias-saas-dev-provisioner'],text=True))[0]
 assert worker['Config']['Labels']['com.docker.compose.project']=='carnicerias-saas-dev'
 assert worker['State']['Health']['Status']=='healthy' and worker['State']['Running']
 subprocess.run(['docker','exec','carnicerias-saas-dev-provisioner','dotnet','/app/Carnicerias.Bootstrap.dll','probe-saas-provisioner'],check=True,capture_output=True)
 before=json.loads((root/'before-containers.json').read_text())
 now={c['Id']:c for c in json.loads(subprocess.check_output(['docker','inspect',*subprocess.check_output(['docker','ps','-aq'],text=True).split()],text=True))}
 for old in before:
  c=now[old['id']]
  assert (c['State']['StartedAt'],c['RestartCount'],c['State']['Status'])==(old['started'],old['restarts'],old['status'])
 folder=root/'backups';folder.mkdir(mode=0o700,exist_ok=True)
 stamp=datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%SZ');dumps=[]
 for label,db in [('torito','carnicerias_saas_dev'),('piloto',database)]:
  dump=folder/(label+'-'+stamp+'.dump');fd=os.open(dump,os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o400)
  with os.fdopen(fd,'wb') as out:
   result=subprocess.run(['docker','exec','carnicerias-saas-dev-db','pg_dump','-U','postgres','-d',db,'-Fc'],stdout=out,stderr=subprocess.PIPE)
  assert result.returncode==0
  with dump.open('rb') as stream:
   result=subprocess.run(['docker','exec','-i','carnicerias-saas-dev-db','pg_restore','-l'],stdin=stream,capture_output=True)
  assert result.returncode==0;dumps.append({'file':dump.name,'bytes':dump.stat().st_size,'tocVerified':True})
 keys=folder/('saas-keys-'+stamp+'.tar.gz');fd=os.open(keys,os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o400)
 with os.fdopen(fd,'wb') as out:
  with tarfile.open(fileobj=out,mode='w:gz') as archive:archive.add(private,arcname='.secrets',recursive=True)
 result={'healthyProvisioner':True,'preexistingContainersUnchanged':len(before),'backups':dumps,'privateKeysBackup':keys.name,'restoreTested':False,'automaticBackups':False}
 (root/'saas-superadmin-final-verification.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))

if __name__=='__main__' and len(__import__('sys').argv)>1:
 phase=__import__('sys').argv[1]
 assert phase in ('enqueue','recover','verify','finish')
 globals()[phase]()
