#!/usr/bin/env python3
import pathlib,subprocess,secrets,os,hashlib,time,json
ROOT=pathlib.Path('/home/usuario/carnicerias-saas-dev')
assert os.getuid()==1000 and (ROOT/'.project').read_text().strip()=='carnicerias-saas-dev'
source=ROOT/'clover-cloud';assert source.is_dir() and not source.is_symlink()
version=hashlib.sha256(b''.join(p.name.encode()+p.read_bytes() for p in sorted(source.iterdir()) if p.is_file())).hexdigest()[:12]
key=ROOT/'.secrets/aspnet/Clover__BridgeKey'
if not key.exists():
 with os.fdopen(os.open(key,os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o400),'w') as f:f.write(secrets.token_hex(32))
assert not key.is_symlink() and key.stat().st_uid==1000 and key.stat().st_mode&0o077==0 and len(key.read_text().strip())==64
build=pathlib.Path('/usr/libexec/docker/cli-plugins/docker-buildx');compose=pathlib.Path('/usr/libexec/docker/cli-plugins/docker-compose')
for binary in [build,compose]:assert binary.is_file() and binary.stat().st_uid==0 and not binary.stat().st_mode&0o022
image='carnicerias/clover-bridge:'+version
subprocess.run([str(build),'build','--load','-t',image,str(source)],check=True,stdout=subprocess.DEVNULL)
(ROOT/'clover.env').write_text('CARNICERIAS_CLOVER_BRIDGE_IMAGE='+image+'\n')
subprocess.run([str(compose),'--project-directory',str(ROOT),'--env-file',str(ROOT/'application.env'),'--env-file',str(ROOT/'clover.env'),'-f',str(ROOT/'compose.yaml'),'-f',str(ROOT/'compose.application.yaml'),'-f',str(ROOT/'compose.clover.yaml'),'up','-d','--no-deps','--wait','--wait-timeout','90','clover-bridge'],check=True)
flag=ROOT/'.secrets/aspnet/Clover__PaymentsEnabled'
if not flag.exists():
 with os.fdopen(os.open(flag,os.O_WRONLY|os.O_CREAT|os.O_EXCL,0o400),'w') as f:f.write('true')
else:assert flag.read_text().strip()=='true'
print(json.dumps({'bridgeImage':image,'publicPorts':False,'paymentsFeatureFlagConfigured':True,'paymentsSent':0}))
