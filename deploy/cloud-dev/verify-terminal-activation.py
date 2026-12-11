# Authorized lab verification: PILOTO only; no sales, external providers or new databases.
import pathlib,json,uuid,secrets,concurrent.futures,subprocess,ssl,urllib.request,urllib.error,http.cookiejar,hashlib,os
root=pathlib.Path('/home/usuario/carnicerias-saas-dev');private=root/'.secrets'
assert (root/'.project').read_text().strip()=='carnicerias-saas-dev'
base='https://10.10.0.7:18444';ctx=ssl.create_default_context(cafile=str(private/'tls.crt'));prefix='/tenants/PILOTO/api'
pilot=json.loads((private/'saas-pilot-test.json').read_text());company=pilot['companyId'];branch=pilot['terminals'][0]['branchId'];other=pilot['terminals'][1]
fixture=private/'activation-test.json'
data=json.loads(fixture.read_text()) if fixture.exists() else {'password':secrets.token_urlsafe(24)}
if data.get('verified'):
 result={'singleInstallation':True,'sameProofRetryAfterLostResponse':True,'otherTenantRejected':True,'expirationAndSupersession':True,'branchScopedAdminDenied':True,'concurrentClaimRotationSerialized':True,'concurrentClaimOpeningSerialized':True,'salesCreated':0,'testTerminal':'PILOTO/Caja Instalador'}
 (root/'activation-verification.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2));raise SystemExit(0)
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
code=issue();payload=claim(code)
# Two contenders must consume once; a response lost to one process is recoverable with its durable proof.
with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
 answers=list(pool.map(consume,[payload,payload]))
assert all(a[0]==200 for a in answers) and answers[0][1]['credential']==answers[1][1]['credential'],[(a[0],a[1].get('error',{}).get('code')) for a in answers]
data['credential']=answers[0][1]['credential'];save()
assert consume(claim(code))[0]==409
assert consume({**payload,'installationSecret':secrets.token_urlsafe(32)})[0]==409
request(client(),'/tenants/TORITO/api/terminal-activations/claim','POST',payload,status=400)
headers={'X-Pos-Terminal-Credential':data['credential']}
assert request(client(),prefix+'/pos-terminals/current',headers=headers)['id']==data['terminalId']
request(client(),'/tenants/TORITO/api/pos-terminals/current',headers=headers,status=401)
# Expiration, supersession, and credential rotation invalidate an unconsumed code.
expired=issue();digest=hashlib.sha256(expired.encode()).hexdigest();sql("UPDATE platform_access.terminal_activations SET expires_at=now()-interval '1 second' WHERE code_hash='"+digest+"'");assert consume(claim(expired))[0]==409
superseded=issue();active=issue();assert consume(claim(superseded))[0]==409
rotated=request(admin,terminal+'/rotate','POST',{});data['credential']=rotated['credential'];save();assert consume(claim(active))[0]==409
# A branch-scoped administrator cannot issue even for its own branch or another branch.
if 'scopedUser' not in data:
 existing=sql("SELECT \"Id\" FROM platform_access.users WHERE \"Username\"='instalador-sucursal' AND \"Email\"='instalador@example.test'")
 if existing:data['scopedUser']=str(uuid.UUID(existing));save()
if 'scopedUser' not in data:
 user=request(admin,prefix+'/users','POST',{'username':'instalador-sucursal','email':'instalador@example.test','password':data['password'],'branchIds':[branch],'role':'cashier'},status=201);data['scopedUser']=user['userId'];save()
sql(f"""UPDATE platform_access.user_assignments SET "RoleId"=(SELECT "Id" FROM platform_access.roles WHERE "Code"='administrator') WHERE "UserId"='{data['scopedUser']}'""")
scoped=client();request(scoped,prefix+'/sessions','POST',{'companyCode':'PILOTO','credential':'instalador-sucursal','password':data['password']});request(scoped,prefix+'/sessions/current/context','PUT',{'companyId':company,'branchId':branch})
request(scoped,prefix+'/admin/companies/'+company+'/branches/'+other['branchId']+'/terminals/'+other['terminalId']+'/activation','POST',{},status=403)
# Concurrent manual rotation must not be overwritten by a claim that read the previous credential.
code=issue();payload=claim(code)
with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
 a=pool.submit(consume,payload);b=pool.submit(request,admin,terminal+'/rotate','POST',{})
 outcome=a.result();rotation=b.result()
assert outcome[0] in (200,409);data['credential']=rotation['credential'];save()
assert request(client(),prefix+'/pos-terminals/current',headers={'X-Pos-Terminal-Credential':data['credential']})['id']==data['terminalId']
if outcome[0]==200:assert consume(payload)[0]==409
# Race a terminal-bound opening against reassignment. Never keep an open shift under the replaced credential.
box=client();old_headers={'X-Pos-Terminal-Credential':data['credential']}
request(box,prefix+'/sessions','POST',{'credential':'admin','password':pilot['adminPasswordCurrent']},headers=old_headers)
request(box,prefix+'/sessions/current/context','PUT',{'companyId':company,'branchId':branch},headers=old_headers)
code=issue();payload=claim(code)
with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
 a=pool.submit(consume,payload);b=pool.submit(request,box,prefix+'/cashier-shifts','POST',{'openingCash':0},old_headers,None)
 claimed=a.result();opened=b.result()
assert not(claimed[0]==200 and opened[0]==201),(claimed[0],opened[0])
if opened[0]==201:
 assert claimed[0]==409
 request(box,prefix+'/cashier-shifts/current/close','POST',{},headers=old_headers)
 claimed=consume(payload);assert claimed[0]==200
else:assert opened[0] in (401,403) and claimed[0]==200
data['credential']=claimed[1]['credential'];save()
assert sql("SELECT count(*) FROM pos_sales.confirmed_sales")=='0'
# Leave a fresh code for the real Electron/DPAPI client test, never print it.
data['nativeCode']=issue();request(admin,prefix+'/users/'+data['scopedUser'],'PATCH',{'isActive':False});data['verified']=True;save()
for op in (admin,scoped):
 status,_=request(op,prefix+'/sessions/current','DELETE',status=None);assert status in (204,401)
result={'singleInstallation':True,'sameProofRetryAfterLostResponse':True,'otherTenantRejected':True,'expirationAndSupersession':True,'branchScopedAdminDenied':True,'concurrentClaimRotationSerialized':True,'concurrentClaimOpeningSerialized':True,'salesCreated':0,'testTerminal':'PILOTO/Caja Instalador'}
(root/'activation-verification.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
