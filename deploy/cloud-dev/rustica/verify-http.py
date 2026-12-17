import pathlib,json,ssl,urllib.request,urllib.error,http.cookiejar,subprocess,os
r=pathlib.Path('/home/usuario/carnicerias-saas-dev');w=r/'migration-rustica-20261217';m=json.loads((w/'migration.json').read_text());i=json.loads((w/'installation-rustica.json').read_text());ctx=ssl.create_default_context(cafile=str(r/'.secrets/tls.crt'));base='https://10.10.0.7:18444';t=next(t for t in i['terminals'] if t['terminalName']=='Caja A');client=urllib.request.build_opener(urllib.request.HTTPSHandler(context=ctx),urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
headers={'Content-Type':'application/json','X-Pos-Terminal-Credential':t['credential']}
def call(path,method='GET',data=None,expected=200):
 req=urllib.request.Request(base+path,data=None if data is None else json.dumps(data).encode(),headers=headers,method=method)
 try:
  with client.open(req,timeout=35) as res:status=res.status;body=res.read()
 except urllib.error.HTTPError as e:status=e.code;body=e.read()
 if status!=expected:
  code=json.loads(body).get('error',{}).get('code','') if body.startswith(b'{') else ''
  raise SystemExit('Verification failed '+path+' HTTP '+str(status)+' '+code)
 return json.loads(body) if body.startswith((b'{',b'[')) else body
p='/tenants/RUSTICA/api'
assert call(p+'/health/ready')['tenant']=='RUSTICA'
assert b'RI POS' in call('/empresas/RUSTICA/')
call(p+'/sessions','POST',{'companyCode':'RUSTICA','credential':m['adminUsername'],'password':m['adminPassword']})
call(p+'/sessions/current/context','PUT',{'companyId':i['companyId'],'branchId':t['branchId']})
terminal=call(p+'/pos-terminals/current');assert terminal['id']==t['terminalId'] and terminal['companyId']==i['companyId'];assert terminal['branchName']=='Alta Cordoba'
for box in i['terminals']:
 headers['X-Pos-Terminal-Credential']=box['credential']
 identity=call(p+'/pos-terminals/current');assert identity['id']==box['terminalId'] and identity['companyId']==i['companyId']
headers['X-Pos-Terminal-Credential']=t['credential']
for code in ['TORITO','PILOTO']:
 assert call('/tenants/'+code+'/api/health/ready')['tenant']==code
prices=call(p+'/catalog/price-lists');assert prices
products=call(p+'/catalog/products?priceListId='+prices[0]['id']+'&page=1&pageSize=100');assert products['totalCount']>=123 if 'totalCount' in products else len(products['items'])>0
arca=call(p+'/admin/arca-settings');assert arca['issuerCuit']=='30710106513'
registry=call(p+'/admin/arca-registry-settings');assert registry['enabled']
clover=call(p+'/admin/payment-gateways/clover');assert clover['isConnected']
connection=call(p+'/admin/payment-gateways/clover/connection','POST');assert connection['status']=='verified'
bindings=call(p+'/admin/payment-gateways/clover/registers');assert any(b['id']==t['terminalId'] and b['deviceId'] for b in bindings['registers'])
db='carnicerias_t_'+m['tenantId'].replace('-','')
query='''SELECT json_build_object('sale',(SELECT d."SaleId" FROM pos_sales.fiscal_documents d JOIN pos_sales.fiscal_document_snapshots s ON s."FiscalDocumentId"=d."Id" WHERE d."Cae" IS NOT NULL AND d."SaleReturnId" IS NULL AND d."IssuerAddress" IS NOT NULL LIMIT 1),'note',(SELECT d."SaleReturnId" FROM pos_sales.fiscal_documents d JOIN pos_sales.fiscal_document_snapshots s ON s."FiscalDocumentId"=d."Id" WHERE d."Cae" IS NOT NULL AND d."SaleReturnId" IS NOT NULL AND d."IssuerAddress" IS NOT NULL LIMIT 1));'''
q=subprocess.run(['docker','exec','-i','carnicerias-saas-dev-db','psql','-U','postgres','-d',db,'-qAt'],input=query,text=True,capture_output=True);assert q.returncode==0;ids=json.loads(q.stdout);assert ids['sale'] and ids['note']
for kind,identity in [('sales',ids['sale']),('returns',ids['note'])]:
 assert call(p+'/admin/receipts/'+kind+'/'+identity+'/document')
 assert len(call(p+'/admin/receipts/'+kind+'/'+identity+'/copy.html'))>200
 pdf=call(p+'/admin/receipts/'+kind+'/'+identity+'/copy.pdf');assert pdf.startswith(b'%PDF')
accounts=call(p+'/admin/accounts');history=call(p+'/admin/history/sales');assert accounts is not None and history is not None
call(p+'/sessions/current','DELETE',expected=204)
result={'rusticaReady':True,'microsite':True,'adminLogin':True,'cajaAIdentity':True,'threeTerminalCredentialsVerified':True,'otherTenantsReady':True,'catalogAccessible':True,'accountsAccessible':True,'historyAccessible':True,'cloverVerified':True,'arcaConfigurationAccessible':True,'registryConfigurationAccessible':True,'cloverAssignedToCajaA':True,'invoiceAndCreditNoteCopiesVerified':True,'salesCreated':0,'invoicesIssued':0}
(w/'http-verification.json').write_text(json.dumps(result,indent=2));print(json.dumps(result))
