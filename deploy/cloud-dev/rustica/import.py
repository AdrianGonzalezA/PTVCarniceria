import pathlib,json,subprocess,os,hashlib,tarfile,uuid
r=pathlib.Path('/home/usuario/carnicerias-saas-dev');w=r/'migration-rustica-20261217';d=json.loads((w/'migration.json').read_text());identity=uuid.UUID(d['tenantId']);assert d['code']=='RUSTICA' and identity.hex=='1f0110e1d42a4e50a009da48ecaea726'
db='carnicerias_t_'+identity.hex;assert (r/'.project').read_text().strip()=='carnicerias-saas-dev'
report=json.loads((w/'export-report.json').read_text());assert hashlib.sha256((w/'rustica.sealed.json').read_bytes()).hexdigest()==report['envelopeSha256']
def sql(q,dbName):
 p=subprocess.run(['docker','exec','-i','carnicerias-saas-dev-db','psql','-U','postgres','-d',dbName,'-qAt','-v','ON_ERROR_STOP=1'],input=q,text=True,capture_output=True);assert p.returncode==0,'Migration metadata operation failed';return p.stdout.strip()
assert sql('SELECT "Code" FROM saas_control.tenant_installations;',db)=='RUSTICA'
assert sql('SELECT count(*) FROM pos_sales.confirmed_sales;',db)=='0'
assert sql('SELECT count(*) FROM platform_access.branches;',db)=='0'
backup=w/'new-tenant-before-import.dump';assert not backup.exists(),'Import was already prepared'
p=subprocess.run(['docker','exec','carnicerias-saas-dev-db','pg_dump','-U','postgres','-d',db,'-Fc'],capture_output=True);assert p.returncode==0
with os.fdopen(os.open(backup,os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o600),'wb') as f:f.write(p.stdout)
assert subprocess.run(['docker','exec','-i','carnicerias-saas-dev-db','pg_restore','--list'],input=p.stdout,capture_output=True).returncode==0
# Keep the tenant unavailable to business clients throughout the import.
for dbName in [db,'carnicerias_saas_dev']:sql('UPDATE saas_control.tenant_directory SET "Status"=\'unavailable\',"Revision"="Revision"+1,"UpdatedAtUtc"=now() WHERE "Code"=\'RUSTICA\';',dbName)
tool=w/'tool';tool.mkdir(mode=0o700)
with tarfile.open(w/'tool.tar.gz') as archive:
 for member in archive.getmembers():
  dest=(tool/member.name).resolve();assert dest==tool.resolve() or tool.resolve() in dest.parents;assert not member.issym() and not member.islnk()
 archive.extractall(tool)
connection=w/'target.connection';secret=(r/'.secrets/postgres_password').read_text().strip();text='Host=db;Port=5432;Database='+db+';Username=postgres;Password="'+secret.replace('"','""')+'"'
with os.fdopen(os.open(connection,os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o400),'w') as f:f.write(text)
image='carnicerias/saas-bootstrap:84494b651070';keys=r/'.secrets/tenant-keys'/identity.hex;assert keys.is_dir()
args=['docker','run','--rm','--user','1000:1000','--network','carnicerias-saas-dev-net','--cpus','0.5','--memory','512m','--pids-limit','128','--cap-drop','ALL','--security-opt','no-new-privileges:true','--read-only','--tmpfs','/tmp:rw,nosuid,noexec,size=128m,mode=1777','-v',str(w)+':/migration','-v',str(keys)+':/tenant-keys/'+identity.hex,'-v',str(r/'.secrets/integration-transfer-private.pem')+':/private/transfer.pem:ro','-e','CARNICERIAS_MIGRATION_CONNECTION_FILE=/migration/target.connection','--entrypoint','dotnet',image,'/migration/tool/Carnicerias.Bootstrap.dll','import-company-saas','/private/transfer.pem','/migration/rustica.sealed.json','/migration/migration.json','/tenant-keys/'+identity.hex,'/migration/import-report.json']
p=subprocess.run(args,text=True,capture_output=True,timeout=180)
print(p.stdout.strip());print(p.stderr.strip())
if p.returncode:raise SystemExit('Import rolled back; new tenant remains unavailable; source and Torito business history retained')
connection.unlink();d['imported']=True;(w/'migration.json').write_text(json.dumps(d));os.chmod(w/'migration.json',0o600)
print(json.dumps({'imported':True,'code':'RUSTICA','database':db,'published':False}))
