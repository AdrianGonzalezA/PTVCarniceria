import pathlib,json,ssl,urllib.request,urllib.error,http.cookiejar,subprocess
root=pathlib.Path("/home/usuario/carnicerias-saas-dev")
private=root/".secrets"
installation=json.loads((private/"installation.json").read_text())
ctx=ssl.create_default_context(cafile=str(private/"tls.crt"))
base="https://10.10.0.7:18444"
def client():
 return urllib.request.build_opener(urllib.request.HTTPSHandler(context=ctx),urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
def call(opener,path,method="GET",data=None,headers=None,expected=200):
 body=None if data is None else json.dumps(data).encode()
 request=urllib.request.Request(base+path,data=body,method=method,headers={"Content-Type":"application/json",**(headers or {})})
 try:
  with opener.open(request,timeout=30) as r: code=r.status; content=r.read()
 except urllib.error.HTTPError as e: code=e.code;content=e.read()
 assert code==expected,(method,path,code)
 return json.loads(content) if content and not path=="/" else content
from concurrent.futures import ThreadPoolExecutor
tenant='/tenants/TORITO'
def route(opener,path,**kwargs): return call(opener,tenant+path,**kwargs)
def jar(opener): return next(h.cookiejar for h in opener.handlers if isinstance(h,urllib.request.HTTPCookieProcessor))
def session_cookie(opener,path): return next(c.value for c in jar(opener) if c.name=='carnicerias.session' and c.path==path)
admin=client(); explicit=client()
assert call(admin,'/api/health/ready')['status']=='ready'
assert route(explicit,'/api/health/ready')['tenant']=='TORITO'
login={'companyCode':'TORITO','credential':'admin','password':(private/'admin_password').read_text()}
call(admin,'/api/sessions',method='POST',data=login)
route(explicit,'/api/sessions',method='POST',data=login)
legacy_cookie=session_cookie(admin,'/api'); routed_cookie=session_cookie(explicit,tenant+'/api')
assert not legacy_cookie.startswith('v1.') and routed_cookie.startswith('v1.')
for opener in (admin,explicit):
 for cookie in jar(opener):
  if cookie.name=='carnicerias.session':
   attributes={k.lower():v for k,v in cookie._rest.items()}
   assert cookie.secure and 'httponly' in attributes and attributes.get('samesite','').lower()=='strict'
for opener,prefix in ((admin,''),(explicit,tenant)):
 options=call(opener,prefix+'/api/operational-contexts')
 company=options[0]['companyId']; branch=options[0]['branches'][0]['branchId']
 call(opener,prefix+'/api/sessions/current/context',method='PUT',data={'companyId':company,'branchId':branch})
 lists=call(opener,prefix+'/api/catalog/price-lists')
 products=call(opener,prefix+'/api/catalog/products?priceListId='+lists[0]['id']+'&pageSize=100')
 assert products['totalItems']==122
 assert call(opener,prefix+'/api/admin/cloud-tenant')['code']=='TORITO'
 fiscal=call(opener,prefix+'/api/admin/arca-settings')
 assert fiscal['certificate']['isAccessible']
 registry=call(opener,prefix+'/api/admin/arca-registry-settings')
 assert registry['certificate']['isAccessible']
 call(opener,prefix+'/api/manufacturer/companies',expected=403)
 call(opener,prefix+'/api/admin/payment-gateways/clover',expected=403)
call(client(),tenant+'/api/sessions/current',headers={'Cookie':'carnicerias.session='+legacy_cookie},expected=401)
call(client(),'/api/sessions/current',headers={'Cookie':'carnicerias.session='+routed_cookie},expected=401)
call(client(),tenant+'/api/sessions/current',headers={'Cookie':'carnicerias.session='+routed_cookie[:-5]+'AAAAA'},expected=401)
call(client(),'/tenants/DESCONOCIDA/api/sessions/current',headers={'Cookie':'carnicerias.session='+routed_cookie},expected=404)
call(client(),'/tenants/torito/api/sessions/current',expected=404)
call(client(),tenant+'/api/sessions',method='POST',data={**login,'companyCode':'OTRA'},expected=401)
assert call(admin,'/api/admin/cloud-tenant',headers={'X-Tenant-Code':'OTRA','X-Tenant-Id':'forged'})['code']=='TORITO'
for terminal,username in zip(installation['terminals'],('caja-centro','caja-norte')):
 box=client();headers={'X-Pos-Terminal-Credential':terminal['credential']}
 assert route(box,'/api/pos-terminals/current',headers=headers)['branchId']==terminal['branchId']
 route(box,'/api/sessions',method='POST',data={'credential':username,'password':(private/'cashier_password').read_text()},headers=headers)
 options=route(box,'/api/operational-contexts',headers=headers)
 assert len(options)==1 and len(options[0]['branches'])==1
 other=next(t for t in installation['terminals'] if t['terminalId']!=terminal['terminalId'])
 route(box,'/api/sessions/current/context',method='PUT',data={'companyId':company,'branchId':other['branchId']},headers=headers,expected=403)
 route(box,'/api/admin/cloud-tenant',headers=headers,expected=403)
 route(box,'/api/sessions/current',method='DELETE',headers=headers,expected=204)
 assert not any(c.name=='carnicerias.session' for c in jar(box))
route(client(),'/api/pos-terminals/current',headers={'X-Pos-Terminal-Credential':'A'*43},expected=401)
with ThreadPoolExecutor(max_workers=4) as pool:
 results=list(pool.map(lambda i:call(client(),('/tenants/TORITO' if i%2 else '')+'/api/health/ready')['status'],range(12)))
 assert all(x=='ready' for x in results)
call(admin,'/api/sessions/current',method='DELETE',expected=204)
route(explicit,'/api/sessions/current',method='DELETE',expected=204)
assert not any(c.name=='carnicerias.session' for c in jar(admin))
assert not any(c.name=='carnicerias.session' for c in jar(explicit))
before=json.loads((root/'before-containers.json').read_text())
now={c['Id']:c for c in json.loads(subprocess.check_output(['docker','inspect',*subprocess.check_output(['docker','ps','-aq'],text=True).split()],text=True))}
for old in before:
 c=now[old['id']]
 assert (c['State']['StartedAt'],c['RestartCount'],c['State']['Status'])==(old['started'],old['restarts'],old['status']),old['name']
result={'rootAliasCompatible':True,'explicitTenantLoginCatalogFiscalReads':True,'scopedProtectedCookiesAndLogout':True,'rawAndTamperedCookiesRejected':True,'unknownTenantNoFallback':True,'headersCannotSelectAnotherTenant':True,'companyCodeMismatchRejected':True,'bothTerminalScopesVerified':True,'invalidTerminalRejected':True,'cloverCallbackBlocked':True,'concurrentHealthRequests':12,'preexistingContainersUnchanged':len(before),'secondDatabaseTested':False,'externalProviderCalls':False}
(root/'routing-http-verification.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
