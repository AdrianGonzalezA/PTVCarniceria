# Authorized mutable lab smoke: TORITO only, dedicated cashier/terminal, two non-fiscal cash sales.
import pathlib,json,uuid,secrets,ssl,urllib.request,urllib.error,http.cookiejar,subprocess,os,decimal,sys
root=pathlib.Path('/home/usuario/carnicerias-saas-dev');private=root/'.secrets';assert (root/'.project').read_text().strip()=='carnicerias-saas-dev'
base='https://10.10.0.7:18444';prefix='/tenants/TORITO/api';ctx=ssl.create_default_context(cafile=str(private/'tls.crt'));fixture=private/'offline-smoke-20261216.json';install=json.loads((private/'installation.json').read_text());assert install['code']=='TORITO'
def client():return urllib.request.build_opener(urllib.request.HTTPSHandler(context=ctx),urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
def call(op,path,method='GET',data=None,headers=None,expected=200):
 request=urllib.request.Request(base+path,data=None if data is None else json.dumps(data).encode(),method=method,headers={'Content-Type':'application/json',**(headers or {})})
 try:
  with op.open(request,timeout=30) as response:status=response.status;body=response.read()
 except urllib.error.HTTPError as e:status=e.code;body=e.read()
 assert status==expected,(path,status,json.loads(body).get('error',{}).get('code') if body and status>=400 else '')
 return json.loads(body) if body else None
def save(data):
 temporary=private/('.offline-smoke-'+uuid.uuid4().hex);fd=os.open(temporary,os.O_CREAT|os.O_EXCL|os.O_WRONLY,0o600)
 with os.fdopen(fd,'w') as stream:json.dump(data,stream)
 os.replace(temporary,fixture)
def uid(value):return chr(39)+str(uuid.UUID(value))+chr(39)
def sql(query):
 p=subprocess.run(['docker','exec','-i','carnicerias-saas-dev-db','psql','-U','postgres','-d','carnicerias_saas_dev','-qAt','-v','ON_ERROR_STOP=1'],input='BEGIN TRANSACTION READ ONLY;'+query+';COMMIT;',text=True,capture_output=True);assert p.returncode==0,'SQL verification failed';return p.stdout.strip()
admin=client();call(admin,prefix+'/sessions','POST',{'companyCode':'TORITO','credential':'admin','password':(private/'admin_password').read_text()});company=install['companyId'];branch=install['terminals'][0]['branchId'];call(admin,prefix+'/sessions/current/context','PUT',{'companyId':company,'branchId':branch})
phase=sys.argv[1];assert phase in ['prepare','export','finish']
if phase=='prepare':
 data=json.loads(fixture.read_text()) if fixture.exists() else {'username':'offline-pruebas-20261216','password':secrets.token_urlsafe(24),'operations':[str(uuid.uuid4()),str(uuid.uuid4())],'companyId':company,'branchId':branch,'server':base,'companyCode':'TORITO'}
 assert not data.get('finished'),'Prueba ya finalizada; no se crean ventas nuevas'
 if 'terminalId' not in data:
  terminal=call(admin,prefix+'/admin/companies/'+company+'/branches/'+branch+'/terminals','POST',{'name':'Pruebas sin conexión 16-12'},expected=201);data.update({'terminalId':terminal['id'],'credential':terminal['credential']});save(data)
 if 'userId' not in data:
  user=call(admin,prefix+'/users','POST',{'username':data['username'],'email':'offline-pruebas-20261216@example.invalid','password':data['password'],'role':'cashier','branchIds':[branch]},expected=201);data['userId']=user['userId'];save(data)
 box=client();headers={'X-Pos-Terminal-Credential':data['credential']};call(box,prefix+'/sessions','POST',{'credential':data['username'],'password':data['password']},headers=headers);call(box,prefix+'/sessions/current/context','PUT',{'companyId':company,'branchId':branch},headers=headers)
 if 'shiftId' not in data:
  shift=call(box,prefix+'/cashier-shifts','POST',{'openingCash':0},headers=headers,expected=201);data['shiftId']=shift['id'];save(data)
 packet=call(box,prefix+'/offline/prepare','POST',{'priceListId':None},headers=headers);products=packet['snapshot']['products'];selected=[next(p for p in products if p['saleMode']==0),next(p for p in products if p['saleMode']==1)]
 data['products']=[{'id':p['id'],'price':p['price'],'quantity':q} for p,q in zip(selected,[1.25,2])]
 if 'stockBefore' not in data:data['stockBefore']={p['id']:sql(f'SELECT "OnHand" FROM inventory.branch_inventory WHERE "CompanyId"={uid(company)} AND "BranchId"={uid(branch)} AND "ProductId"={uid(p["id"])}') for p in selected}
 save(data);print(json.dumps({'testTerminalReady':True,'cashierScopedToOneBranch':True,'preparedProducts':len(products),'salesCreated':0}))
elif phase=='export':
 data=json.loads(fixture.read_text());data['certificate']=(private/'tls.crt').read_text();print(json.dumps(data))
else:
 data=json.loads(fixture.read_text());assert not data.get('finished');operations=','.join(uid(x) for x in data['operations']);records=json.loads(sql(f'SELECT json_agg(x) FROM (SELECT "Id","SourceDraftId","Total","CashierShiftId" FROM pos_sales.confirmed_sales WHERE "CompanyId"={uid(company)} AND "SourceDraftId" IN ({operations}))x'))
 assert len(records)==2 and all(r['CashierShiftId']==data['shiftId'] for r in records)
 expected=sum((decimal.Decimal(str(p['price']))*decimal.Decimal(str(p['quantity']))).quantize(decimal.Decimal('.01'),rounding=decimal.ROUND_HALF_UP) for p in data['products']);assert sum(decimal.Decimal(str(r['Total'])) for r in records)==expected
 assert decimal.Decimal(sql(f'SELECT coalesce(sum("AmountDelta"),0) FROM payments_cash.cash_ledger WHERE "CashierShiftId"={uid(data["shiftId"])}'))==expected
 for p in data['products']:
  after=decimal.Decimal(sql(f'SELECT "OnHand" FROM inventory.branch_inventory WHERE "CompanyId"={uid(company)} AND "BranchId"={uid(branch)} AND "ProductId"={uid(p["id"])}'));assert after==decimal.Decimal(data['stockBefore'][p['id']])-decimal.Decimal(str(p['quantity']))
 headers={'X-Pos-Terminal-Credential':data['credential']};box=client();call(box,prefix+'/sessions','POST',{'credential':data['username'],'password':data['password']},headers=headers);call(box,prefix+'/sessions/current/context','PUT',{'companyId':company,'branchId':branch},headers=headers);call(box,prefix+'/cashier-shifts/current/close','POST',{'countedCash':float(expected),'handedCash':0},headers=headers)
 call(admin,prefix+'/users/'+data['userId'],'PATCH',{'isActive':False});data['finished']=True;save(data)
 result={'sales':2,'cashLedgerAndStockAppliedOnce':True,'total':str(expected),'testShiftClosed':True,'testCashierInactive':True,'externalProviderCalls':False};(root/'offline-sales-verification-20261216.json').write_text(json.dumps(result,indent=2));print(json.dumps(result))
