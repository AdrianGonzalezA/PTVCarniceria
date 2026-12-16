# Read-only callback smoke: no real OAuth state, provider call or business operation.
import ssl,urllib.request,urllib.error
base='https://clover-sandbox.nuestromundo.ar'
checks=[('/tenants/TORITO/clover/callback?state=invalid&code=invalid&merchant_id=PBZBS7GECFJS1',400),('/tenants/PILOTO/clover/callback',404),('/api/sessions',404)]
for path,expected in checks:
 try:
  with urllib.request.urlopen(urllib.request.Request(base+path,headers={'User-Agent':'RI-POS-Lab/0.3'}),timeout=20) as r:status=r.status;kind=r.headers.get('Content-Type','');body=r.read(4096)
 except urllib.error.HTTPError as e:status=e.code;kind=e.headers.get('Content-Type','');body=e.read(4096)
 assert status==expected,(path.split('?')[0],status,expected)
 assert b'<app-root' not in body,'Callback returned application shell'
 print(path.split('?')[0]+': '+str(status))
