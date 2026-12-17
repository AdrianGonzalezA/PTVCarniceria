import pathlib,json,uuid,os,subprocess,tarfile,datetime,hashlib
r=pathlib.Path('/home/usuario/carnicerias-saas-dev');w=r/'migration-rustica-20261217';m=json.loads((w/'migration.json').read_text());assert m['published'] and m['cloverMoved'];tid=uuid.UUID(m['tenantId']).hex;db='carnicerias_t_'+tid
assert (r/'.project').read_text().strip()=='carnicerias-saas-dev'
backup=r/'backups'/('rustica-final-'+datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%SZ'));backup.mkdir(mode=0o700)
p=subprocess.run(['docker','exec','carnicerias-saas-dev-db','pg_dump','-U','postgres','-d',db,'-Fc'],capture_output=True);assert p.returncode==0
with os.fdopen(os.open(backup/'rustica.dump',os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o600),'wb') as f:f.write(p.stdout)
assert subprocess.run(['docker','exec','-i','carnicerias-saas-dev-db','pg_restore','--list'],input=p.stdout,capture_output=True).returncode==0
with tarfile.open(backup/'private-resources.tar.gz','w:gz') as tar:
 for item in [r/'.secrets/tenant-keys'/tid,r/'.secrets/tenant-resources'/(tid+'.json'),r/'.secrets/tenant-resources'/(tid+'.connection'),r/'.secrets/provisioner-tenants'/tid,w/'installation-rustica.json',r/'.secrets/integration-transfer-private.pem',w/'migration.json']:
  assert item.exists();tar.add(item,arcname=str(item.relative_to(r)))
os.chmod(backup/'private-resources.tar.gz',0o600)
manifest={'database':db,'dumpSha256':hashlib.sha256(p.stdout).hexdigest(),'tocVerified':True,'restoreTested':False,'afterProviderVerification':True}
(backup/'manifest.json').write_text(json.dumps(manifest,indent=2));os.chmod(backup/'manifest.json',0o600)
m['finalBackup']=str(backup);m['cloverLaunchPathConfirmed']=True;(w/'migration.json').write_text(json.dumps(m));os.chmod(w/'migration.json',0o600)
assert not (w/'target.connection').exists()
print(json.dumps({'backup':str(backup),'tocVerified':True,'secretsIncluded':True,'temporaryConnectionRemoved':True}))
