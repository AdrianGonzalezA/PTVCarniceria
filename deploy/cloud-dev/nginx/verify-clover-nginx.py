# Run as usuario: temporary loopback Nginx, real API TLS, no root or public changes.
import pathlib,subprocess,tempfile,socket,time,json,signal,os,sys
root=pathlib.Path('/home/usuario/carnicerias-saas-dev');assert os.getuid()==1000 and (root/'.project').read_text().strip()=='carnicerias-saas-dev'
source=pathlib.Path(sys.argv[1]).resolve();assert source.name=='clover-sandbox-https.conf'
folder=pathlib.Path(tempfile.mkdtemp(prefix='nginx-clover-check-',dir=root));cert=folder/'test.crt';key=folder/'test.key';vhost=folder/'site.conf';main=folder/'nginx.conf'
for port in [18445]:
 with socket.socket() as sock:sock.bind(('127.0.0.1',port))
subprocess.run(['openssl','req','-x509','-newkey','rsa:2048','-nodes','-days','1','-subj','/CN=clover-sandbox.rinformaticos.com.ar','-addext','subjectAltName=DNS:clover-sandbox.rinformaticos.com.ar','-keyout',str(key),'-out',str(cert)],capture_output=True,check=True)
os.chmod(key,0o600)
text=source.read_text().replace('listen 443 ssl;','listen 127.0.0.1:18445 ssl;').replace('/var/lib/ri-pos-clover-acme/config/live/ri-pos-clover/fullchain.pem',str(cert)).replace('/var/lib/ri-pos-clover-acme/config/live/ri-pos-clover/privkey.pem',str(key)).replace('/var/log/nginx/ri-pos-clover-access.log',str(folder/'access.log')).replace('/var/log/nginx/ri-pos-clover-error.log',str(folder/'error.log')).replace('/etc/nginx/ri-pos-clover-upstream-ca.crt',str(root/'.secrets/tls.crt'))
vhost.write_text(text);main.write_text('pid '+str(folder/'nginx.pid')+';error_log '+str(folder/'master.log')+';events {} http { include '+str(vhost)+'; }')
command=['nginx','-p',str(folder)+'/', '-c',str(main)]
subprocess.run(command+['-t'],capture_output=True,check=True)
proc=subprocess.Popen(command+['-g','daemon off;'],stdout=subprocess.DEVNULL,stderr=subprocess.PIPE)
def get(path,method='GET'):
 r=subprocess.run(['curl','--silent','--show-error','--noproxy','*','--path-as-is','--max-time','10','--cacert',str(cert),'--resolve','clover-sandbox.rinformaticos.com.ar:18445:127.0.0.1','-X',method,'-w','\n%{http_code}','https://clover-sandbox.rinformaticos.com.ar:18445'+path],capture_output=True,text=True)
 if r.returncode:raise RuntimeError('Loopback HTTP failed')
 body,status=r.stdout.rsplit('\n',1);return int(status),body
try:
 for _ in range(40):
  try:
   with socket.create_connection(('127.0.0.1',18445),timeout=.2):break
  except OSError:time.sleep(.05)
 else:raise RuntimeError('Isolated Nginx did not start')
 checks=[]
 for path,method,want in [('/clover/status','GET',200),('/tenants/TORITO/clover/callback?state=ri-smoke-query-marker&code=invalid&merchant_id=PBZBS7GECFJS1','GET',400),('/api/sessions','GET',404),('/tenants/TORITO/api/users','GET',404),('/tenants/TORITO/clover/callback','POST',405),('/api/../tenants/TORITO/clover/callback','GET',404),('/tenants/%54ORITO/clover/callback','GET',404)]:
  status,body=get(path,method);assert status==want,(path.split('?')[0],status,want);checks.append({'path':path.split('?')[0],'method':method,'status':status})
 assert json.loads(get('/clover/status')[1])['ingress']=='linux-nginx'
 # A wrong upstream trust anchor must block the API; only the isolated master is reloaded.
 vhost.write_text(text.replace(str(root/'.secrets/tls.crt'),str(cert)))
 proc.send_signal(signal.SIGHUP)
 for _ in range(30):
  status,_=get('/tenants/TORITO/clover/status')
  if status==502:break
  time.sleep(.05)
 else:raise AssertionError('Wrong upstream CA was accepted')
 guard=subprocess.run(['bash',str(source.with_name('activate-clover-ingress.sh'))],capture_output=True,text=True)
 assert guard.returncode==1 and 'Ejecutar con sudo en RI-VM' in guard.stdout
 result={'rootGuardRejectsUnprivilegedActivation':True,'syntaxValid':True,'httpsChecks':checks,'wrongUpstreamCaRejected':True,'queryNotLogged':True,'realNginxChanged':False,'providerCalls':False,'payments':False}
finally:
 proc.terminate()
 try:proc.wait(timeout=5)
 except subprocess.TimeoutExpired:proc.kill();proc.wait(timeout=5)
assert 'ri-smoke-query-marker' not in (folder/'access.log').read_text()
(folder/'verification.json').write_text(json.dumps(result,indent=2));print(json.dumps(result))
