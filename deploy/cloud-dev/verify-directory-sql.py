import pathlib,json,subprocess,os,uuid
root=pathlib.Path('/home/usuario/carnicerias-saas-dev'); private=root/'.secrets'
assert (root/'.project').read_text().strip()=='carnicerias-saas-dev'
def sql(text,user='postgres',ok=True):
 r=subprocess.run(['docker','exec','-i','carnicerias-saas-dev-db','psql','-U',user,'-d','carnicerias_saas_dev','-qAt','-v','ON_ERROR_STOP=1'],input=text,text=True,capture_output=True)
 assert (r.returncode==0)==ok,'Resultado SQL inesperado'
 return r.stdout.strip()
query="""SELECT jsonb_build_object('revision',"Revision",'created',"CreatedAtUtc",'updated',"UpdatedAtUtc",'schema',"SchemaVersion",'status',"Status") FROM saas_control.tenant_directory;"""
before=sql(query)
assert json.loads(before)['status']=='ready'
image=json.loads(subprocess.check_output(['docker','inspect','carnicerias-saas-dev-api'],text=True))[0]['Config']['Image'].replace('saas-api:','saas-bootstrap:')
base=['docker','run','--rm','--user','1000:1000','--network','carnicerias-saas-dev-net','--cpus','0.5','--memory','512m','--memory-swap','512m','--cap-drop','ALL','--security-opt','no-new-privileges:true','--read-only','--tmpfs','/tmp:rw,nosuid,noexec,size=128m,mode=1777','-v',str(private)+':/private:ro','-e','CARNICERIAS_CLOUD_OWNER_CONNECTION_FILE=/private/owner_connection',image]
for command in ('register-cloud-tenant','show-cloud-tenant'):
 r=subprocess.run(base+[command,'/private/installation.json'],capture_output=True,text=True,timeout=60)
 assert r.returncode==0,command
assert sql(query)==before,'Reintento modificó metadata'
manifest=json.loads((private/'installation.json').read_text()); manifest['tenantId']=str(uuid.uuid4())
bad=private/('directory-invalid-'+uuid.uuid4().hex+'.json')
try:
 fd=os.open(bad,os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o600)
 with os.fdopen(fd,'w') as f: json.dump(manifest,f)
 r=subprocess.run(base+['register-cloud-tenant','/private/'+bad.name],capture_output=True,text=True,timeout=60)
 assert r.returncode!=0,'Conflicto aceptado'
finally: bad.unlink(missing_ok=True)
assert sql(query)==before
sql('SELECT "SchemaVersion" FROM saas_control.tenant_directory; SELECT max("MigrationId") FROM public."__EFMigrationsHistory";',user='carnicerias_saas_app')
for operation in ('UPDATE saas_control.tenant_directory SET "Revision"="Revision" WHERE false;','DELETE FROM saas_control.tenant_directory WHERE false;','INSERT INTO saas_control.tenant_directory SELECT * FROM saas_control.tenant_directory WHERE false;'):
 sql(operation,user='carnicerias_saas_app',ok=False)
assert sql(query)==before
result={'registrationIdempotent':True,'conflictingIdentityRejected':True,'runtimeDirectoryAndSchemaRead':True,'runtimeControlWritesDenied':True,'directoryRevision':json.loads(before)['revision']}
(root/'directory-sql-verification.json').write_text(json.dumps(result,indent=2)); print(json.dumps(result))
