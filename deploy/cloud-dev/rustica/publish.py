import pathlib,json,uuid,secrets,hashlib,os,subprocess,tarfile,datetime
r=pathlib.Path('/home/usuario/carnicerias-saas-dev');w=r/'migration-rustica-20261217';m=json.loads((w/'migration.json').read_text());assert m['imported'] and m['cloverMoved'];tid=uuid.UUID(m['tenantId']).hex;db='carnicerias_t_'+tid;company=str(uuid.UUID(m['companyId']))
def sql(q,database=db):
 p=subprocess.run(['docker','exec','-i','carnicerias-saas-dev-db','psql','-U','postgres','-d',database,'-qAt','-v','ON_ERROR_STOP=1'],input=q,text=True,capture_output=True);assert p.returncode==0,'Migration finalization SQL failed';return p.stdout.strip()
assert sql('SELECT "Status" FROM saas_control.tenant_directory WHERE "Code"=\'RUSTICA\';')=='unavailable'
assert sql('SELECT count(*) FROM platform_access.sessions;')=='0'
assert sql('SELECT count(*) FROM payments_cash.clover_register_settings;','carnicerias_saas_dev')=='0'
assert sql('SELECT count(*) FROM payments_cash.clover_register_settings WHERE "PosTerminalId"=\'47b6dae9-1a91-4ab6-9c53-dc4a80baf482\';')=='1'
terminals=json.loads(sql('SELECT json_agg(json_build_object(\'terminalId\',t."Id",\'terminalName\',t."Name",\'branchId\',t."BranchId",\'branchName\',b."Name")) FROM platform_access.pos_terminals t JOIN platform_access.branches b ON b."Id"=t."BranchId" WHERE t."IsActive" AND NOT t."IsHistorical";'));assert len(terminals)==3
# Initial provisioning of new credentials during the unavailable migration window; history and shifts stay intact.
credentialFile=w/'installation-rustica.json';assert not credentialFile.exists()
for t in terminals:
 t['credential']=secrets.token_urlsafe(32);assert len(t['credential'])==43
 digest=hashlib.sha256(t['credential'].encode()).hexdigest();terminal=str(uuid.UUID(t['terminalId']))
 sql('UPDATE platform_access.pos_terminals SET "CredentialHash"=\''+digest+'\' WHERE "CompanyId"=\''+company+'\' AND "Id"=\''+terminal+'\';')
i={'code':'RUSTICA','tenantId':m['tenantId'],'companyId':company,'companyName':'Carniceria Rustica SRL','terminals':terminals}
with os.fdopen(os.open(credentialFile,os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o600),'w') as f:json.dump(i,f)
resource=r/'.secrets/tenant-resources'/(tid+'.json');data=json.loads(resource.read_text());assert data['tenantId']==m['tenantId'];data['resource']['integrationsEnabled']=True
replacement=resource.with_name('.rustica-resource.tmp');replacement.write_text(json.dumps(data));os.chmod(replacement,0o400);os.replace(replacement,resource)
for database in [db,'carnicerias_saas_dev']:sql('UPDATE saas_control.tenant_directory SET "Status"=\'ready\',"Revision"="Revision"+1,"UpdatedAtUtc"=now() WHERE "Code"=\'RUSTICA\';',database)
backup=r/'backups'/('rustica-ready-'+datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%SZ'));backup.mkdir(mode=0o700)
p=subprocess.run(['docker','exec','carnicerias-saas-dev-db','pg_dump','-U','postgres','-d',db,'-Fc'],capture_output=True);assert p.returncode==0
with os.fdopen(os.open(backup/'rustica.dump',os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o600),'wb') as f:f.write(p.stdout)
assert subprocess.run(['docker','exec','-i','carnicerias-saas-dev-db','pg_restore','--list'],input=p.stdout,capture_output=True).returncode==0
with tarfile.open(backup/'rustica-private-resources.tar.gz','w:gz') as tar:
 for p in [r/'.secrets/tenant-keys'/tid,resource,r/'.secrets/tenant-resources'/(tid+'.connection'),credentialFile,r/'.secrets/integration-transfer-private.pem']:
  assert p.exists();tar.add(p,arcname=p.name)
os.chmod(backup/'rustica-private-resources.tar.gz',0o600)
m['published']=True;m['finalBackup']=str(backup);(w/'migration.json').write_text(json.dumps(m));os.chmod(w/'migration.json',0o600)
print(json.dumps({'published':'RUSTICA','boxes':len(terminals),'newCredentials':True,'cloverSourceUnlinked':True,'backup':str(backup)}))
