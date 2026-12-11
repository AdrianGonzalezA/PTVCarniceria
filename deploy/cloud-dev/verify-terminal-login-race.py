# Authorized lab verification: PILOTO only; no sales, external providers or new databases.
import pathlib,json,uuid,secrets,concurrent.futures,subprocess,ssl,urllib.request,urllib.error,http.cookiejar,hashlib,os
root=pathlib.Path('/home/usuario/carnicerias-saas-dev');private=root/'.secrets'
assert (root/'.project').read_text().strip()=='carnicerias-saas-dev'
base='https://10.10.0.7:18444';ctx=ssl.create_default_context(cafile=str(private/'tls.crt'));prefix='/tenants/PILOTO/api'
pilot=json.loads((private/'saas-pilot-test.json').read_text());company=pilot['companyId'];branch=pilot['terminals'][0]['branchId'];other=pilot['terminals'][1]
fixture=private/'activation-test.json'
data=json.loads(fixture.read_text()) if fixture.exists() else {'password':secrets.token_urlsafe(24)}
def save():
 tmp=private/('.activation-'+uuid.uuid4().hex);fd=os.open(tmp,os.O_CREAT|os.O_EXCL|os.O_WRONLY,0o600)
 with os.fdopen(fd,'w') as f:json.dump(data,f)
 os.replace(tmp,fixture)
def client():return urllib.request.build_opener(urllib.request.HTTPSHandler(context=ctx),urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
def request(op,path,method='GET',payload=None,headers=None,status=200):
 body=None if payload is None else json.dumps(payload).encode();r=urllib.request.Request(base+path,data=body,method=method,headers={'Content-Type':'application/json',**(headers or {})})
 try:
  with op.open(r,timeout=30) as response:code=response.status;raw=response.read()
 except urllib.error.HTTPError as e:code=e.code;raw=e.read()
 result=json.loads(raw) if raw else None
 if status is not None:assert code==status,(path,code)
 return result if status is not None else (code,result)
def sql(text):
 database='carnicerias_t_'+uuid.UUID(pilot['tenantId']).hex
 p=subprocess.run(['docker','exec','-i','carnicerias-saas-dev-db','psql','-U','postgres','-d',database,'-qAt','-v','ON_ERROR_STOP=1'],input=text,text=True,capture_output=True)
 assert p.returncode==0,'SQL check failed';return p.stdout.strip()
admin=client();request(admin,prefix+'/sessions','POST',{'companyCode':'PILOTO','credential':'admin','password':pilot['adminPasswordCurrent']});request(admin,prefix+'/sessions/current/context','PUT',{'companyId':company,'branchId':branch})
terminal_path=prefix+'/admin/companies/'+company+'/branches/'+branch+'/terminals'
if 'terminalId' not in data:
 result=request(admin,terminal_path,'POST',{'name':'Caja Instalador'},status=201);data.update({'terminalId':result['id'],'credential':result['credential']});save()
terminal=terminal_path+'/'+data['terminalId']
def issue():return request(admin,terminal+'/activation','POST',{})['code']
def claim(code,installation=None,secret=None):return {'code':code,'installationId':installation or str(uuid.uuid4()),'installationSecret':secret or secrets.token_urlsafe(32)}
def consume(payload):return request(client(),prefix+'/terminal-activations/claim','POST',payload,status=None)

# Hold the terminal lock while both requests validate the same old credential.
data['credential']=request(admin,terminal+'/rotate','POST',{})['credential'];save()
old=data['credential'];old_headers={'X-Pos-Terminal-Credential':old};code=issue();payload=claim(code)
database='carnicerias_t_'+uuid.UUID(pilot['tenantId']).hex
lock_sql="BEGIN;SELECT pg_advisory_xact_lock(1128352847,hashtext('"+data['terminalId']+"'));SELECT pg_sleep(3);COMMIT;"
barrier=subprocess.Popen(['docker','exec','-i','carnicerias-saas-dev-db','psql','-U','postgres','-d',database,'-qAt','-v','ON_ERROR_STOP=1'],stdin=subprocess.PIPE,stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True)
barrier.stdin.write(lock_sql);barrier.stdin.close()
import time
for attempt in range(30):
 if sql("SELECT count(*) FROM pg_locks WHERE locktype='advisory' AND classid=1128352847 AND granted")!='0':break
 time.sleep(.05)
else:raise AssertionError('Barrier not acquired')
box=client()
with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
 login=pool.submit(request,box,prefix+'/sessions','POST',{'credential':'admin','password':pilot['adminPasswordCurrent']},old_headers,None)
 for attempt in range(30):
  if sql("SELECT count(*) FROM pg_stat_activity WHERE wait_event='advisory'")!='0':break
  time.sleep(.05)
 else:raise AssertionError('Login did not wait on lifecycle lock')
 activate=pool.submit(consume,payload)
 result_login=login.result();result_activation=activate.result()
assert barrier.wait(timeout=10)==0
assert result_activation[0]==200 and result_login[0]==200,(result_activation[0],result_login[0])
new=result_activation[1]['credential'];data['credential']=new
if result_login[0]==200:
 request(box,prefix+'/sessions/current',headers={'X-Pos-Terminal-Credential':new},status=401)
assert sql(f"""SELECT count(*) FROM platform_access.sessions WHERE "PosTerminalId"='{data['terminalId']}' AND "RevokedAtUtc" IS NULL""")=='0'
data['nativeCode']=issue();save();request(admin,prefix+'/sessions/current','DELETE',status=204)
report={'overlappedLoginAndClaim':True,'noSurvivingPreviousTerminalSession':True,'lockWaitBarrier':True}
(root/'activation-login-race-verification.json').write_text(json.dumps(report,indent=2));print(json.dumps(report))
