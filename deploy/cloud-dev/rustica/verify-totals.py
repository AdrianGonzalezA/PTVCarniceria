import subprocess,json,pathlib
sql='''BEGIN TRANSACTION READ ONLY;
SELECT jsonb_build_object(
'products',(SELECT count(*) FROM catalog_pricing.products WHERE "CompanyId"='__COMPANY__'),
'customers',(SELECT count(*) FROM customers_credit.customers WHERE "CompanyId"='__COMPANY__'),
'sales',(SELECT count(*) FROM pos_sales.confirmed_sales WHERE "CompanyId"='__COMPANY__'),
'salesTotal',(SELECT coalesce(sum("Total"),0)::text FROM pos_sales.confirmed_sales WHERE "CompanyId"='__COMPANY__'),
'fiscalDocuments',(SELECT count(*) FROM pos_sales.fiscal_documents WHERE "CompanyId"='__COMPANY__'),
'fiscalTotal',(SELECT coalesce(sum("Total"),0)::text FROM pos_sales.fiscal_documents WHERE "CompanyId"='__COMPANY__'),
'returns',(SELECT count(*) FROM pos_sales.sale_returns WHERE "CompanyId"='__COMPANY__'),
'returnsTotal',(SELECT coalesce(sum("Total"),0)::text FROM pos_sales.sale_returns WHERE "CompanyId"='__COMPANY__'),
'cashRows',(SELECT count(*) FROM payments_cash.cash_ledger WHERE "CompanyId"='__COMPANY__'),
'cashTotal',(SELECT coalesce(sum("AmountDelta"),0)::text FROM payments_cash.cash_ledger WHERE "CompanyId"='__COMPANY__'),
'accountCharges',(SELECT coalesce(sum("Amount"),0)::text FROM customers_credit.sale_charges WHERE "CompanyId"='__COMPANY__'),
'collections',(SELECT coalesce(sum("Amount"),0)::text FROM customers_credit.collection_receipts WHERE "CompanyId"='__COMPANY__'),
'stockOnHand',(SELECT coalesce(sum("OnHand"),0)::text FROM inventory.branch_inventory WHERE "CompanyId"='__COMPANY__'),
'stockReserved',(SELECT coalesce(sum("Reserved"),0)::text FROM inventory.branch_inventory WHERE "CompanyId"='__COMPANY__'),
'shifts',(SELECT count(*) FROM payments_cash.cashier_shifts WHERE "CompanyId"='__COMPANY__'),
'terminals',(SELECT count(*) FROM platform_access.pos_terminals WHERE "CompanyId"='__COMPANY__'));
COMMIT;'''
def run(args,company):
 p=subprocess.run(args,input=sql.replace('__COMPANY__',company),text=True,capture_output=True);assert p.returncode==0,'Totals query failed';return json.loads(p.stdout)
a=run(['docker','exec','-i','carnicerias-pos-test-20261007','psql','-U','postgres','-d','carnicerias_test_visual','-qAt','-v','ON_ERROR_STOP=1'],'102ee262-53e1-48ed-9756-7c2c84bccb44')
b=run(['ssh','-i','C:/Users/agonzalez/.ssh/vera_ri_vm','-o','IdentitiesOnly=yes','-o','BatchMode=yes','usuario@10.10.0.7','docker exec -i carnicerias-saas-dev-db psql -U postgres -d carnicerias_t_1f0110e1d42a4e50a009da48ecaea726 -qAt -v ON_ERROR_STOP=1'],'c5a8acbc-e588-4d7e-852e-c1e0f77737a8')
assert a==b,'Source and destination totals differ'
p=pathlib.Path('C:/Proyectos/Carnicerias/.local-backups/merge-main-20261016/.local-backups/migration-rustica-20261217/financial-verification.json');p.write_text(json.dumps({'verified':True,'source':a,'target':b},indent=2))
print(json.dumps({'totalsMatch':True,'products':b['products'],'customers':b['customers'],'sales':b['sales'],'documents':b['fiscalDocuments'],'returns':b['returns'],'terminals':b['terminals']}))
