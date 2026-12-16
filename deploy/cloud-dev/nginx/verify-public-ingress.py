# Public HTTPS verification only. No valid OAuth state or provider call.
import json,urllib.request,urllib.error
base='https://clover-sandbox.rinformaticos.com.ar'
checks=[('/clover/status',200),('/tenants/TORITO/clover/callback?state=invalid&code=invalid&merchant_id=PBZBS7GECFJS1',400),('/api/sessions',404),('/tenants/TORITO/api/users',404),('/tenants/DESCONOCIDA/clover/callback',404)]
for path,expected in checks:
 request=urllib.request.Request(base+path,headers={'User-Agent':'RI-POS-Lab/0.3'})
 try:
  with urllib.request.urlopen(request,timeout=20) as r:status=r.status;body=r.read(4096)
 except urllib.error.HTTPError as e:status=e.code;body=e.read(4096)
 assert status==expected,(path.split('?')[0],status,expected)
 if path=='/clover/status':assert json.loads(body)['ingress']=='linux-nginx'
 assert b'<app-root' not in body
 print(path.split('?')[0]+': '+str(status))
