import pathlib,json,uuid,subprocess,os,tarfile
r=pathlib.Path('/home/usuario/carnicerias-saas-dev');w=r/'migration-rustica-20261217';d=json.loads((w/'migration.json').read_text());assert d['imported'] and d['code']=='RUSTICA';tid=uuid.UUID(d['tenantId']).hex
assert (r/'.secrets/aspnet/CloudTenant__IntegrationsEnabled').read_text().strip()=='false'
with tarfile.open(w/'tool-clover.tar.gz') as tar:
 for member in tar.getmembers():
  dest=(w/'tool'/member.name).resolve();assert (w/'tool').resolve() in dest.parents or dest==(w/'tool').resolve();assert not member.issym() and not member.islnk()
 tar.extractall(w/'tool')
p=w/'target.connection';password=(r/'.secrets/postgres_password').read_text().strip()
with os.fdopen(os.open(p,os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o400),'w') as f:f.write('Host=db;Port=5432;Database=carnicerias_t_'+tid+';Username=postgres;Password="'+password.replace('"','""')+'"')
args=['docker','run','--rm','--user','1000:1000','--network','carnicerias-saas-dev-net','--read-only','--tmpfs','/tmp:rw,nosuid,noexec,size=128m,mode=1777','--cpus','0.5','--memory','512m','--cap-drop','ALL','--security-opt','no-new-privileges:true','-v',str(w)+':/migration','-v',str(r/'.secrets/data-protection')+':/source-keys:ro','-v',str(r/'.secrets/tenant-keys'/tid)+':/tenant-keys/'+tid,'-v',str(r/'.secrets/owner_connection')+':/private/source.connection:ro','-e','CARNICERIAS_MIGRATION_SOURCE_FILE=/private/source.connection','-e','CARNICERIAS_MIGRATION_CONNECTION_FILE=/migration/target.connection','--entrypoint','dotnet','carnicerias/saas-bootstrap:84494b651070','/migration/tool/Carnicerias.Bootstrap.dll','move-clover-saas','/migration/migration.json','/source-keys','/tenant-keys/'+tid]
res=subprocess.run(args,text=True,capture_output=True,timeout=90);print(res.stdout.strip());print(res.stderr.strip());assert res.returncode==0,'Clover move failed; inspect source and destination before retrying';p.unlink();d['cloverMoved']=True;(w/'migration.json').write_text(json.dumps(d));os.chmod(w/'migration.json',0o600)
