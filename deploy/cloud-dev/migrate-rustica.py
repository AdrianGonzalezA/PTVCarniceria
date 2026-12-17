#!/usr/bin/env python3
"""Operator migration for the explicitly authorized La Rustica lab; never runs from tenant HTTP."""
import pathlib,json,subprocess,os,datetime,ssl,urllib.request,http.cookiejar,uuid,secrets,tarfile,sys
ROOT=pathlib.Path('/home/usuario/carnicerias-saas-dev');assert os.getuid()==1000 and (ROOT/'.project').read_text().strip()=='carnicerias-saas-dev'
PRIVATE=ROOT/'.secrets';WORK=ROOT/'migration-rustica-20261217';WORK.mkdir(mode=0o700,exist_ok=True);os.chmod(WORK,0o700)
FIXTURE=WORK/'migration.json';phase=sys.argv[1];assert phase in ['prepare','complete-prepare','provision','status']
def save(x):
 p=WORK/'.migration.tmp'
 with os.fdopen(os.open(p,os.O_WRONLY|os.O_CREAT|os.O_TRUNC,0o600),'w') as f:json.dump(x,f)
 os.replace(p,FIXTURE)
def sql(q,db='carnicerias_saas_dev'):
 p=subprocess.run(['docker','exec','-i','carnicerias-saas-dev-db','psql','-U','postgres','-d',db,'-qAt','-v','ON_ERROR_STOP=1'],input=q,text=True,capture_output=True)
 if p.returncode:raise SystemExit('Migration SQL failed; destination unchanged or transaction rolled back')
 return p.stdout.strip()
def request(path,method='GET',data=None,expected=200):
 req=urllib.request.Request('https://10.10.0.7:18444'+path,data=None if data is None else json.dumps(data).encode(),headers={'Content-Type':'application/json'},method=method)
 with client.open(req,timeout=40) as r:
  assert r.status==expected
  body=r.read();return json.loads(body) if body else None
if phase=='complete-prepare':
 data=json.loads(FIXTURE.read_text());assert pathlib.Path(data['backup']).is_dir()
 assert sql('SELECT "IssuerCuit" FROM saas_control.tenant_directory WHERE "Code"=\'TORITO\';')==data['toritoDemoCuit']
 resources=PRIVATE/'tenant_resources';items=json.loads(resources.read_text());found=[i for i in items if i['connectionSecretReference']=='torito-runtime-connection'];assert len(found)==1;found[0]['integrationsEnabled']=False
 replacement=PRIVATE/'.migration-resources';replacement.write_text(json.dumps(items,indent=2));os.chmod(replacement,0o400);os.replace(replacement,resources)
 flag=PRIVATE/'aspnet/CloudTenant__IntegrationsEnabled';replacement=flag.with_name('.migration-integrations');replacement.write_text('false');os.chmod(replacement,0o400);os.replace(replacement,flag)
 data['toritoConverted']=True;save(data);print(json.dumps({'toritoDemo':True,'integrationsDisabled':True,'backupPreserved':True}));sys.exit(0)
if phase=='prepare':
 assert not FIXTURE.exists(),'Migration already prepared'
 existing=json.loads(sql('SELECT json_agg(row_to_json(d)) FROM saas_control.tenant_directory d;'));assert {x['Code'] for x in existing}=={'TORITO','PILOTO'}
 torito=next(x for x in existing if x['Code']=='TORITO');assert torito['IssuerCuit']=='30710106513'
 assert sql('SELECT count(*) FROM payments_cash.clover_payment_intents WHERE "ConfirmedSaleId" IS NULL AND "Status"<>3;')=='0','Active Clover payment must be reconciled'
 stamp=datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%SZ');backup=ROOT/'backups'/('rustica-migration-'+stamp);backup.mkdir(mode=0o700)
 dump=subprocess.run(['docker','exec','carnicerias-saas-dev-db','pg_dump','-U','postgres','-d','carnicerias_saas_dev','-Fc'],capture_output=True);assert dump.returncode==0 and len(dump.stdout)>1000
 with os.fdopen(os.open(backup/'control-torito.dump',os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o600),'wb') as f:f.write(dump.stdout)
 toc=subprocess.run(['docker','exec','-i','carnicerias-saas-dev-db','pg_restore','--list'],input=dump.stdout,capture_output=True);assert toc.returncode==0
 with tarfile.open(backup/'private-resources.tar.gz','w:gz') as tar:
  for name in ['data-protection','tenant_resources','aspnet','installation.json']:
   p=PRIVATE/name;assert p.exists();tar.add(p,arcname=name)
 os.chmod(backup/'private-resources.tar.gz',0o600)
 data={'requestId':str(uuid.uuid4()),'code':'RUSTICA','sourceCompanyId':'102ee262-53e1-48ed-9756-7c2c84bccb44','issuerCuit':'30710106513','adminUsername':'saas-admin','adminPassword':secrets.token_urlsafe(30),'toritoTenantId':torito['TenantId'],'toritoCompanyId':torito['CompanyId'],'toritoDemoCuit':'20999999991','backup':str(backup)};save(data)
 # Identity change and local directory remain coherent; no business history is rewritten.
 demo=data['toritoDemoCuit'];company=str(uuid.UUID(torito['CompanyId']))
 sql('BEGIN;UPDATE platform_access.arca_company_settings SET "IssuerCuit"=\''+demo+'\',"UpdatedAtUtc"=now() WHERE "CompanyId"=\''+company+'\';UPDATE saas_control.tenant_directory SET "IssuerCuit"=\''+demo+'\',"Revision"="Revision"+1,"UpdatedAtUtc"=now() WHERE "Code"=\'TORITO\';UPDATE saas_operator.tenant_provisioning_jobs SET "IssuerCuit"=\''+demo+'\',"UpdatedAtUtc"=now() WHERE "Code"=\'TORITO\';COMMIT;')
 resources=PRIVATE/'tenant_resources';items=json.loads(resources.read_text());found=[i for i in items if i['connectionSecretReference']=='torito-runtime-connection'];assert len(found)==1;found[0]['integrationsEnabled']=False;replacement=PRIVATE/'.migration-resources';replacement.write_text(json.dumps(items,indent=2));os.chmod(replacement,0o400);os.replace(replacement,resources)
 flag=PRIVATE/'aspnet/CloudTenant__IntegrationsEnabled';temporary=flag.with_name('.migration-integrations');temporary.write_text('false');os.chmod(temporary,0o400);os.replace(temporary,flag)
 data['toritoConverted']=True;save(data);print(json.dumps({'toritoDemo':True,'integrationsDisabled':True,'backup':str(backup)}))
else:
 data=json.loads(FIXTURE.read_text());ctx=ssl.create_default_context(cafile=str(PRIVATE/'tls.crt'));client=urllib.request.build_opener(urllib.request.HTTPSHandler(context=ctx),urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
 request('/superadmin/api/sessions','POST',{'credential':'superadmin','password':(PRIVATE/'saas_operator_password').read_text()})
 if phase=='provision':
  result=request('/superadmin/api/tenants','POST',{'requestId':data['requestId'],'name':'Carniceria Rustica SRL','code':'RUSTICA','issuerCuit':data['issuerCuit'],'adminUsername':data['adminUsername'],'adminEmail':'saas-admin@rustica.example.test','adminPassword':data['adminPassword']},202)
  assert result['code']=='RUSTICA';data.update(tenantId=result['tenantId'],companyId=result['companyId']);save(data);print(json.dumps({'requested':'RUSTICA','tenantId':data['tenantId'],'companyId':data['companyId']}))
 else:
  tenants=request('/superadmin/api/tenants');match=next((t for t in tenants if t['code']=='RUSTICA'),None);print(json.dumps({'rustica':match}))
 request('/superadmin/api/sessions/current','DELETE',expected=204)
