-- La Rustica demo: pan suelto/kg IVA 10.5%, Bimbo 400 g/unidad IVA 21%.
-- Source notes and reference prices: tools/data/rustica-pan-20261209.json.
-- Inserts only; does not change existing catalog, prices, sales or reservations.
\set ON_ERROR_STOP on
BEGIN ISOLATION LEVEL SERIALIZABLE;
SET LOCAL lock_timeout='5s';
SELECT pg_advisory_xact_lock(hashtextextended('rustica-pan-20261209',0));
DO $guard$ BEGIN
 IF current_database()<>'carnicerias_test_visual' THEN RAISE EXCEPTION 'Wrong lab database'; END IF;
 IF NOT EXISTS(SELECT 1 FROM platform_access.companies c JOIN platform_access.branches b ON b."CompanyId"=c."Id" WHERE c."Id"='102ee262-53e1-48ed-9756-7c2c84bccb44' AND c."Name"='Carniceria Rustica SRL' AND c."IsActive" AND b."Id"='0d5723bb-ac42-4f69-ab3a-4a23591abdf2' AND b."IsActive") THEN RAISE EXCEPTION 'Wrong company/branch'; END IF;
END $guard$;
CREATE TEMP TABLE rustica_bread(code text PRIMARY KEY,name text,unit text,sale_mode integer,amount numeric(12,2),stock numeric(12,3),rate numeric(5,2),tax_id uuid,ean text) ON COMMIT DROP;
INSERT INTO rustica_bread VALUES
 ('50083','Pan común fresco por kg','kg',0,6990,50,10.5,'ede1b79b-575c-490d-bb76-550f503d73d3',NULL),
 ('50084','Pan blanco Bimbo 400 g','unidad',1,6020,24,21,'1a156ff1-0797-4250-bca9-a4e43715c433','7793890261233');
DO $seed$
DECLARE
 company_id CONSTANT uuid:='102ee262-53e1-48ed-9756-7c2c84bccb44';
 branch_id CONSTANT uuid:='0d5723bb-ac42-4f69-ab3a-4a23591abdf2';
 actor_id uuid;list_id uuid;category_id uuid;effective_at timestamptz:=clock_timestamp();
BEGIN
 SELECT "Id" INTO STRICT actor_id FROM platform_access.users WHERE "CompanyId"=company_id AND "Username"='rustica-admin' AND "IsActive";
 SELECT "Id" INTO STRICT list_id FROM catalog_pricing.price_lists WHERE "CompanyId"=company_id AND "Name"='Mostrador' AND "IsActive";
 SELECT "Id" INTO STRICT category_id FROM catalog_pricing.categories WHERE "CompanyId"=company_id AND "Name"='Almacén' AND "IsActive";
 IF NOT EXISTS(SELECT 1 FROM catalog_pricing.branch_price_lists WHERE "CompanyId"=company_id AND "BranchId"=branch_id AND "PriceListId"=list_id AND "IsActive") THEN RAISE EXCEPTION 'Mostrador list is not enabled for branch'; END IF;
 IF (SELECT count(*) FROM rustica_bread s JOIN catalog_pricing.tax_catalog_entries t ON t."Id"=s.tax_id AND t."CompanyId"=company_id AND t."Kind"=0 AND t."RatePercent"=s.rate AND t."IsActive")<>2 THEN RAISE EXCEPTION 'VAT catalog mismatch'; END IF;
 IF EXISTS(SELECT 1 FROM rustica_bread s JOIN catalog_pricing.products p ON p."CompanyId"=company_id AND (p."NormalizedCode" IN(s.code,s.ean) OR p."ScalePlu"=s.code OR lower(p."Name")=lower(s.name)) WHERE p."Id"<>md5('rustica-bread-20261209:'||s.code)::uuid) THEN RAISE EXCEPTION 'Product code, PLU, EAN or name already used'; END IF;
 IF EXISTS(SELECT 1 FROM rustica_bread s JOIN catalog_pricing.product_codes p ON p."CompanyId"=company_id AND p."NormalizedCode" IN(s.code,s.ean) WHERE p."ProductId"<>md5('rustica-bread-20261209:'||s.code)::uuid) THEN RAISE EXCEPTION 'Alternate code already used'; END IF;
 IF EXISTS(SELECT 1 FROM rustica_bread s JOIN catalog_pricing.products p ON p."Id"=md5('rustica-bread-20261209:'||s.code)::uuid WHERE p."CompanyId"<>company_id OR p."CategoryId"<>category_id OR p."Code"<>s.code OR p."NormalizedCode"<>s.code OR p."ScalePlu" IS DISTINCT FROM s.code OR p."Name"<>s.name OR p."Unit"<>s.unit OR p."SaleMode"<>s.sale_mode OR NOT p."IsActive") THEN RAISE EXCEPTION 'Existing seed product was changed; review manually'; END IF;
 INSERT INTO catalog_pricing.products("Id","CompanyId","CategoryId","Code","NormalizedCode","Name","Unit","SaleMode","Cost","IsActive","AllowSaleWithoutStock","ScalePlu")
 SELECT md5('rustica-bread-20261209:'||s.code)::uuid,company_id,category_id,s.code,s.code,s.name,s.unit,s.sale_mode,NULL,TRUE,FALSE,s.code FROM rustica_bread s ON CONFLICT("Id") DO NOTHING;
 INSERT INTO catalog_pricing.product_codes("ProductId","NormalizedCode","CompanyId","Code","IsActive","Kind")
 SELECT md5('rustica-bread-20261209:'||s.code)::uuid,s.ean,company_id,s.ean,TRUE,'SaleAlternative' FROM rustica_bread s WHERE s.ean IS NOT NULL ON CONFLICT("ProductId","NormalizedCode") DO NOTHING;
 INSERT INTO catalog_pricing.product_prices("Id","CompanyId","PriceListId","ProductId","Amount","EffectiveFromUtc","EffectiveToUtc","ChangedByUserId")
 SELECT md5('rustica-bread-price-20261209:'||s.code)::uuid,company_id,list_id,md5('rustica-bread-20261209:'||s.code)::uuid,s.amount,effective_at,NULL,actor_id FROM rustica_bread s WHERE NOT EXISTS(SELECT 1 FROM catalog_pricing.product_prices p WHERE p."CompanyId"=company_id AND p."PriceListId"=list_id AND p."ProductId"=md5('rustica-bread-20261209:'||s.code)::uuid);
 INSERT INTO catalog_pricing.product_tax_rules("Id","CompanyId","ProductId","Treatment","RatePercent","TaxCatalogEntryId","ChangedByUserId","EffectiveFromUtc","EffectiveToUtc")
 SELECT md5('rustica-bread-vat-20261209:'||s.code)::uuid,company_id,md5('rustica-bread-20261209:'||s.code)::uuid,0,s.rate,s.tax_id,actor_id,effective_at,NULL FROM rustica_bread s WHERE NOT EXISTS(SELECT 1 FROM catalog_pricing.product_tax_rules t WHERE t."CompanyId"=company_id AND t."ProductId"=md5('rustica-bread-20261209:'||s.code)::uuid);
 WITH added AS(INSERT INTO inventory.branch_inventory("CompanyId","BranchId","ProductId","OnHand","Reserved")
 SELECT company_id,branch_id,md5('rustica-bread-20261209:'||s.code)::uuid,s.stock,0 FROM rustica_bread s ON CONFLICT("CompanyId","BranchId","ProductId") DO NOTHING RETURNING "ProductId","OnHand")
 INSERT INTO inventory.inventory_movements("Id","CompanyId","BranchId","ProductId","UserId","OperationId","Kind","QuantityDelta","Reason","CreatedAtUtc")
 SELECT md5('rustica-bread-stock-20261209:'||a."ProductId"::text)::uuid,company_id,branch_id,a."ProductId",actor_id,md5('rustica-bread-stock-op-20261209:'||a."ProductId"::text)::uuid,0,a."OnHand",'Stock ficticio para demo pan 09/12/2026; no es compra ni existencia comercial',effective_at FROM added a;
 IF (SELECT count(*) FROM rustica_bread s JOIN catalog_pricing.products p ON p."Id"=md5('rustica-bread-20261209:'||s.code)::uuid AND p."CompanyId"=company_id JOIN catalog_pricing.product_prices pp ON pp."ProductId"=p."Id" AND pp."CompanyId"=company_id AND pp."PriceListId"=list_id AND pp."EffectiveToUtc" IS NULL AND pp."EffectiveFromUtc"<=effective_at AND pp."Amount"=s.amount JOIN catalog_pricing.product_tax_rules t ON t."ProductId"=p."Id" AND t."CompanyId"=company_id AND t."EffectiveToUtc" IS NULL AND t."EffectiveFromUtc"<=effective_at AND t."Treatment"=0 AND t."RatePercent"=s.rate AND t."TaxCatalogEntryId"=s.tax_id)<>2 THEN RAISE EXCEPTION 'Price/VAT verification failed'; END IF;
 IF NOT EXISTS(SELECT 1 FROM catalog_pricing.product_codes WHERE "CompanyId"=company_id AND "ProductId"=md5('rustica-bread-20261209:50084')::uuid AND "NormalizedCode"='7793890261233' AND "IsActive" AND "Kind"='SaleAlternative') THEN RAISE EXCEPTION 'Bimbo EAN verification failed'; END IF;
END $seed$;
SELECT p."Code",p."Name",c."Name" AS category,p."Unit",p."SaleMode",p."ScalePlu",pp."Amount",t."RatePercent",i."OnHand",i."Reserved"
FROM catalog_pricing.products p JOIN catalog_pricing.categories c ON c."Id"=p."CategoryId" AND c."CompanyId"=p."CompanyId"
JOIN catalog_pricing.product_prices pp ON pp."ProductId"=p."Id" AND pp."CompanyId"=p."CompanyId" AND pp."EffectiveToUtc" IS NULL
JOIN catalog_pricing.product_tax_rules t ON t."ProductId"=p."Id" AND t."CompanyId"=p."CompanyId" AND t."EffectiveToUtc" IS NULL
JOIN inventory.branch_inventory i ON i."ProductId"=p."Id" AND i."CompanyId"=p."CompanyId" AND i."BranchId"='0d5723bb-ac42-4f69-ab3a-4a23591abdf2'
WHERE p."CompanyId"='102ee262-53e1-48ed-9756-7c2c84bccb44' AND p."Code" IN('50083','50084') ORDER BY p."Code";
COMMIT;
