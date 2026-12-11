#!/usr/bin/env python3
"""Operator-only setup for the authorized Linux SaaS project; never invoked by tenant HTTP."""
import base64,hashlib,hmac,json,os,pathlib,platform,secrets,subprocess,sys
ROOT=pathlib.Path('/home/usuario/carnicerias-saas-dev')
def require(value,message):
 if not value: raise SystemExit(message)
def run(args,**kwargs):
 result=subprocess.run(args,text=True,capture_output=True,**kwargs)
 require(result.returncode==0,'Falló un paso de preparación del control SaaS; revisar permisos y evidencia privada.')
 return result.stdout.strip()
def sql(text): return run(['docker','exec','-i','carnicerias-saas-dev-db','psql','-U','postgres','-d','carnicerias_saas_dev','-qAt','-v','ON_ERROR_STOP=1'],input=text)
require(platform.node()=='RI-VM' and os.getuid()==1000 and (ROOT/'.project').read_text().strip()=='carnicerias-saas-dev','Destino no autorizado')
require(len(sys.argv)==2 and sys.argv[1].startswith('carnicerias/saas-bootstrap:'),'Imagen de bootstrap requerida')
private=ROOT/'.secrets'; require(not private.is_symlink(),'Directorio privado inesperado')
def secret(name):
 path=private/name; require(not path.is_symlink(),'Secreto no confiable')
 if not path.exists():
  fd=os.open(path,os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o400)
  with os.fdopen(fd,'w') as stream: stream.write(secrets.token_urlsafe(32))
 return path.read_text().strip()
def verifier(password):
 salt=secrets.token_bytes(16);salted=hashlib.pbkdf2_hmac('sha256',password.encode(),salt,4096)
 client=hmac.new(salted,b'Client Key','sha256').digest();stored=hashlib.sha256(client).digest();server=hmac.new(salted,b'Server Key','sha256').digest()
 enc=lambda x:base64.b64encode(x).decode()
 return 'SCRAM-SHA-256$4096:'+enc(salt)+'$'+enc(stored)+':'+enc(server)
for role,name,flags in [('carnicerias_saas_control_api','control_api_password','NOCREATEDB NOCREATEROLE'),('carnicerias_saas_provisioner','provisioner_password','CREATEDB CREATEROLE')]:
 exists=sql("SELECT EXISTS(SELECT 1 FROM pg_roles WHERE rolname='"+role+"')")=='t'
 require(not exists or (private/name).exists(),'Rol existente sin secreto; no se restablece')
 password=secret(name)
 if not exists: sql('CREATE ROLE '+role+" LOGIN NOSUPERUSER NOINHERIT NOREPLICATION NOBYPASSRLS "+flags+" PASSWORD '"+verifier(password)+"';")
 expected='t|t' if 'provisioner' in role else 'f|f'
 require(sql("SELECT rolcreatedb,rolcreaterole FROM pg_roles WHERE rolname='"+role+"' AND rolcanlogin AND NOT rolsuper AND NOT rolreplication AND NOT rolbypassrls AND NOT rolinherit")==expected,'Privilegios del rol inesperados')
require(sql("SELECT count(*) FROM pg_auth_members m JOIN pg_roles u ON u.oid=m.member WHERE u.rolname='carnicerias_saas_control_api'")=='0','La API de control tiene membresías no autorizadas')
require(sql("""SELECT count(*) FROM pg_auth_members m JOIN pg_roles r ON r.oid=m.roleid JOIN pg_roles u ON u.oid=m.member
WHERE u.rolname='carnicerias_saas_provisioner' AND NOT COALESCE(
(CASE WHEN r.rolname ~ '^ct_[0-9a-f]{32}_(owner|app)$'
 THEN shobj_description(r.oid,'pg_authid')='carnicerias-saas:'||substring(r.rolname,4,32)::uuid::text ELSE false END
AND r.rolcanlogin AND NOT r.rolsuper AND NOT r.rolcreatedb AND NOT r.rolcreaterole AND NOT r.rolreplication AND NOT r.rolbypassrls
AND NOT EXISTS(SELECT 1 FROM pg_auth_members outbound WHERE outbound.member=r.oid)),false)""")=='0','El aprovisionador tiene membresías ajenas; no se modifican roles desconocidos')
secret('saas_operator_password')
for directory in ('provisioner-tenants','tenant-resources','tenant-keys'):
 path=private/directory;require(not path.is_symlink(),'Directorio de recursos inesperado');path.mkdir(mode=0o700,exist_ok=True);os.chmod(path,0o700)
for name,user,password_name,size in [('control_api_connection','carnicerias_saas_control_api','control_api_password',10),('provisioner_connection','carnicerias_saas_provisioner','provisioner_password',5)]:
 path=private/name;require(not path.is_symlink(),'Archivo de conexión inesperado')
 text='Host=db;Port=5432;Database=carnicerias_saas_dev;Username='+user+';Password='+secret(password_name)+';Maximum Pool Size='+str(size)
 if path.exists(): require(path.read_text()==text,'No sustituir credencial de control existente')
 else:
  fd=os.open(path,os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o400)
  with os.fdopen(fd,'w') as stream:stream.write(text)
print(run(['docker','run','--rm','--user','1000:1000','--network','carnicerias-saas-dev-net','--cpus','0.5','--memory','512m','--memory-swap','512m','--cap-drop','ALL','--security-opt','no-new-privileges:true','--read-only','--tmpfs','/tmp:rw,nosuid,noexec,size=128m,mode=1777','-v',str(private)+':/private:ro','-e','CARNICERIAS_CLOUD_OWNER_CONNECTION_FILE=/private/owner_connection','-e','CARNICERIAS_SAAS_OPERATOR_PASSWORD_FILE=/private/saas_operator_password',sys.argv[1],'setup-saas-control'],timeout=120))
sql('''
REVOKE ALL ON SCHEMA saas_operator FROM PUBLIC,carnicerias_saas_app;
REVOKE ALL ON ALL TABLES IN SCHEMA saas_operator FROM PUBLIC,carnicerias_saas_app;
GRANT CONNECT ON DATABASE carnicerias_saas_dev TO carnicerias_saas_app,carnicerias_saas_control_api,carnicerias_saas_provisioner;
REVOKE CONNECT ON DATABASE carnicerias_saas_dev FROM PUBLIC;
GRANT USAGE ON SCHEMA saas_operator TO carnicerias_saas_control_api,carnicerias_saas_provisioner;
GRANT SELECT ON saas_operator.operator_users TO carnicerias_saas_control_api;
GRANT SELECT,INSERT,UPDATE,DELETE ON saas_operator.operator_sessions TO carnicerias_saas_control_api;
GRANT SELECT,INSERT ON saas_operator.tenant_provisioning_jobs TO carnicerias_saas_control_api;
GRANT UPDATE ("Status","ErrorCode","UpdatedAtUtc","LastRetriedBy") ON saas_operator.tenant_provisioning_jobs TO carnicerias_saas_control_api;
GRANT SELECT ON saas_operator.tenant_provisioning_jobs TO carnicerias_saas_provisioner;
GRANT UPDATE ("Status","ErrorCode","UpdatedAtUtc","Attempts") ON saas_operator.tenant_provisioning_jobs TO carnicerias_saas_provisioner;
GRANT USAGE ON SCHEMA saas_control TO carnicerias_saas_control_api,carnicerias_saas_provisioner;
GRANT SELECT ON saas_control.tenant_directory TO carnicerias_saas_control_api,carnicerias_saas_provisioner;
GRANT INSERT,UPDATE ON saas_control.tenant_directory TO carnicerias_saas_provisioner;
''')
require(sql("SELECT has_table_privilege('carnicerias_saas_app','saas_operator.operator_users','SELECT') OR has_table_privilege('carnicerias_saas_app','saas_operator.operator_sessions','SELECT') OR has_table_privilege('carnicerias_saas_app','saas_operator.tenant_provisioning_jobs','SELECT')")=='f','Se expusieron tablas de control al rol comercial')
require(sql("SELECT has_table_privilege('carnicerias_saas_control_api','platform_access.users','SELECT') OR has_table_privilege('carnicerias_saas_provisioner','platform_access.users','SELECT')")=='f','Control o worker heredaron acceso comercial')
# Additive terminal activation tables for every registered, verified SaaS database before API rollout.
import re,uuid
activation_sql=(ROOT/'terminal-activation.sql').read_text()
entries=json.loads(sql("""SELECT COALESCE(jsonb_agg(jsonb_build_object('tenantId',"TenantId",'companyId',"CompanyId",'code',"Code")),'[]'::jsonb) FROM saas_control.tenant_directory"""))
for entry in entries:
 identity=uuid.UUID(entry['tenantId']);company=uuid.UUID(entry['companyId']);code=entry['code']
 require(re.fullmatch('[A-Z0-9][A-Z0-9-]{0,38}[A-Z0-9]',code),'Código registrado inválido')
 database='carnicerias_saas_dev' if code=='TORITO' else 'carnicerias_t_'+identity.hex
 owner='carnicerias_saas_owner' if code=='TORITO' else 'ct_'+identity.hex+'_owner'
 runtime='carnicerias_saas_app' if code=='TORITO' else 'ct_'+identity.hex+'_app'
 def tenant_sql(text):return run(['docker','exec','-i','carnicerias-saas-dev-db','psql','-U','postgres','-d',database,'-qAt','-v','ON_ERROR_STOP=1'],input=text)
 require(tenant_sql("SELECT pg_get_userbyid(datdba) FROM pg_database WHERE datname='"+database+"'")==owner,'Owner de tenant inesperado')
 require(tenant_sql(f"""SELECT count(*) FROM saas_control.tenant_installations WHERE "TenantId"='{identity}' AND "CompanyId"='{company}' AND "Code"='{code}'""")=='1','Vínculo local inesperado')
 tenant_sql('BEGIN;SET LOCAL ROLE "'+owner+'";'+activation_sql+';GRANT SELECT,INSERT,UPDATE,DELETE ON platform_access.terminal_activations TO "'+runtime+'";COMMIT;')
 require(tenant_sql("SELECT count(*) FROM information_schema.columns WHERE table_schema='platform_access' AND table_name='terminal_activations'")=='14','Esquema de activación incompleto')
print('Esquema de activación SaaS preparado; bases Windows excluidas.')

print('Control SaaS preparado con roles separados; credenciales privadas conservadas.')
