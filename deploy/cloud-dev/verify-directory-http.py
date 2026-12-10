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
admin=client()
assert call(admin,"/api/health/ready")["tenant"]=="TORITO"
assert b"<app-root" in call(admin,"/")
call(admin,"/api/sessions","POST",{"companyCode":"TORITO","credential":"admin","password":(private/"admin_password").read_text()})
contexts=call(admin,"/api/operational-contexts")
assert len(contexts)==1 and len(contexts[0]["branches"])==2
company=contexts[0]["companyId"]
branch=contexts[0]["branches"][0]["branchId"]
call(admin,"/api/sessions/current/context","PUT",{"companyId":company,"branchId":branch})
directory=call(admin,"/api/admin/cloud-tenant")
assert directory["code"]=="TORITO" and directory["status"]=="ready"
assert set(directory)=={"tenantId","companyId","code","name","status","schemaVersion","revision"},set(directory)
fiscal_before=call(admin,"/api/admin/arca-settings")
bad={k:fiscal_before.get(k) for k in ("issuerCuit","pointOfSale","issuerName","issuerAddress","issuerIibb","issuerActivityStartDate")}
bad["issuerCuit"]="20111111112" if fiscal_before["issuerCuit"]!="20111111112" else "20222222223"
assert call(admin,"/api/admin/arca-settings","PUT",bad,expected=409)["error"]["code"]=="TENANT_FISCAL_IDENTITY_IMMUTABLE"
assert call(admin,"/api/admin/arca-settings")["issuerCuit"]==fiscal_before["issuerCuit"]
lists=call(admin,"/api/catalog/price-lists")
assert len(lists)==1
categories=call(admin,"/api/catalog/categories?priceListId="+lists[0]["id"])
assert len(categories)==7
products=call(admin,"/api/catalog/products?priceListId="+lists[0]["id"]+"&pageSize=100")
assert products["totalItems"]==122 and len(products["items"])==100
fiscal=call(admin,"/api/admin/arca-settings")
assert fiscal["certificate"]["isAccessible"] and not fiscal["certificate"]["isExpired"]
registry=call(admin,"/api/admin/arca-registry-settings")
assert registry["certificate"]["isAccessible"] and not registry["certificate"]["isExpired"]
call(admin,"/api/admin/payment-gateways/mercado-pago")
call(admin,"/api/manufacturer/companies",expected=403)
call(client(),"/api/sessions","POST",{"companyCode":"OTRO","credential":"admin","password":(private/"admin_password").read_text()},expected=401)
for terminal,username in zip(installation["terminals"],("caja-centro","caja-norte")):
 box=client()
 headers={"X-Pos-Terminal-Credential":terminal["credential"]}
 identity=call(box,"/api/pos-terminals/current",headers=headers)
 assert identity["branchId"]==terminal["branchId"]
 call(box,"/api/sessions","POST",{"credential":username,"password":(private/"cashier_password").read_text()},headers=headers)
 options=call(box,"/api/operational-contexts",headers=headers)
 assert len(options)==1 and len(options[0]["branches"])==1
 assert options[0]["branches"][0]["branchId"]==terminal["branchId"]
 call(box,"/api/admin/cloud-tenant",headers=headers,expected=403)
 other=next(t for t in installation["terminals"] if t["terminalId"]!=terminal["terminalId"])
 call(box,"/api/sessions/current/context","PUT",{"companyId":company,"branchId":other["branchId"]},headers=headers,expected=403)
 call(box,"/api/sessions/current","DELETE",headers=headers,expected=204)
call(admin,"/api/sessions/current","DELETE",expected=204)
before=json.loads((root/"before-containers.json").read_text())
now={c["Id"]:c for c in json.loads(subprocess.check_output(["docker","inspect",*subprocess.check_output(["docker","ps","-aq"],text=True).split()],text=True))}
for old in before:
 c=now[old["id"]]
 assert (c["State"]["StartedAt"],c["RestartCount"],c["State"]["Status"]) == (old["started"],old["restarts"],old["status"]),old["name"]
result={"tenantDirectoryPublicDto":True,"cashierDirectoryDenied":True,"fiscalIdentityChangeDenied":True,"httpsAndCertificate":True,"portal":True,"adminLogin":True,"branches":2,"terminals":2,"products":122,"categories":7,"terminalScopeDeniedCrossBranch":True,"unknownCompanyDenied":True,"manufacturerBlocked":True,"integrationsReadableWithoutExternalCalls":True,"pfxLoadOnLinux":True,"preexistingContainersUnchanged":len(before)}
(root/"directory-http-verification.json").write_text(json.dumps(result,indent=2))
print(json.dumps(result,indent=2))
