-- La Rustica expansion inspired by public photos; reference prices 2026-12-07.
-- Provenance: tools/data/rustica-demo-expansion-20261207.json. Lab only.
\set ON_ERROR_STOP on
BEGIN ISOLATION LEVEL SERIALIZABLE;
SET LOCAL lock_timeout = '5s';
SELECT pg_advisory_xact_lock(hashtextextended('rustica-demo-expansion-20261207', 0));
DO $guard$ BEGIN
  IF current_database() <> 'carnicerias_test_visual' THEN RAISE EXCEPTION 'Only the authorized lab database is allowed'; END IF;
  IF NOT EXISTS (SELECT 1 FROM platform_access.companies c JOIN platform_access.branches b ON b."CompanyId"=c."Id" WHERE c."Id"='102ee262-53e1-48ed-9756-7c2c84bccb44' AND b."Id"='0d5723bb-ac42-4f69-ab3a-4a23591abdf2' AND c."Name"='Carniceria Rustica SRL' AND c."IsActive" AND b."IsActive") THEN RAISE EXCEPTION 'La Rustica / Alta Cordoba identity mismatch'; END IF;
  IF NOT EXISTS (SELECT 1 FROM catalog_pricing.price_lists WHERE "CompanyId"='102ee262-53e1-48ed-9756-7c2c84bccb44' AND "Name"='Mostrador' AND "IsActive") THEN RAISE EXCEPTION 'Active Mostrador price list missing'; END IF;
END $guard$;
CREATE TEMP TABLE rustica_demo_catalog(category_name text, code text PRIMARY KEY, product_name text, unit_name text, sale_mode integer, amount numeric(12,2), opening_stock numeric(12,3), scale_plu text UNIQUE, ean text UNIQUE) ON COMMIT DROP;
INSERT INTO rustica_demo_catalog VALUES
    ('Almacén', 'RD-38644', 'Queso Gruyere Horma x 1 Kg La Quesera', 'kg', 0, 52690, 50, '50070', NULL),
    ('Bebidas', 'RD-16912', 'Vino Alma Mora Malbec 750cc', 'unidad', 1, 8204, 48, '50071', '7790240042108'),
    ('Bebidas', 'RD-402464', 'Vino Malbec 750 Cc Killka', 'unidad', 1, 11000, 48, '50072', '7798074865191'),
    ('Bebidas', 'RD-397366', 'Vino Cabernet Sauvignon 750 Ml Benjamin', 'unidad', 1, 7100, 48, '50073', '7790070760562'),
    ('Bebidas', 'RD-411720', 'Vino Chardonnay 750 Cc Santa Julia', 'unidad', 1, 7350, 48, '50074', '7791728247800'),
    ('Bebidas', 'RD-3094623', 'Vino Sauvignon Blanc X 750 Cc Alambrado', 'unidad', 1, 11800, 48, '50075', '7791728006407'),
    ('Bebidas', 'RD-355164', 'Vino Rosado Malbec 750 Cc La Linda', 'unidad', 1, 11700, 48, '50076', '7791203003389'),
    ('Verdulería', 'RD-13032', 'Naranja Ombligo Elegida Por Kg', 'kg', 0, 2499, 50, '50077', NULL),
    ('Verdulería', 'RD-200428', 'Mandarina Murcot Por Kg', 'kg', 0, 3299, 50, '50078', NULL),
    ('Verdulería', 'RD-1060', 'Limón X Kg', 'kg', 0, 2999, 50, '50079', NULL),
    ('Verdulería', 'RD-13021', 'Pera Packhan Elegida Por Kg', 'kg', 0, 3899, 50, '50080', NULL),
    ('Verdulería', 'RD-509', 'Zapallo Coreano Dulce Por Kg', 'kg', 0, 3999, 50, '50081', NULL),
    ('Verdulería', 'RD-66377', 'Repollo Blanco Por Kg', 'kg', 0, 1999, 50, '50082', NULL);
DO $seed$
DECLARE
  company_id CONSTANT uuid := '102ee262-53e1-48ed-9756-7c2c84bccb44';
  branch_id CONSTANT uuid := '0d5723bb-ac42-4f69-ab3a-4a23591abdf2';
  actor_id uuid; list_id uuid;
BEGIN
  SELECT "Id" INTO STRICT actor_id FROM platform_access.users WHERE "CompanyId"=company_id AND "Username"='rustica-admin' AND "IsActive";
  SELECT "Id" INTO STRICT list_id FROM catalog_pricing.price_lists WHERE "CompanyId"=company_id AND "Name"='Mostrador' AND "IsActive";
  IF NOT EXISTS (SELECT 1 FROM catalog_pricing.branch_price_lists WHERE "CompanyId"=company_id AND "BranchId"=branch_id AND "PriceListId"=list_id AND "IsActive") THEN RAISE EXCEPTION 'Mostrador is not enabled for Alta Cordoba'; END IF;
  IF (SELECT count(*) FROM catalog_pricing.categories WHERE "CompanyId"=company_id AND "IsActive")<>7 THEN RAISE EXCEPTION 'Exactly seven active categories required'; END IF;
  IF EXISTS (SELECT 1 FROM catalog_pricing.categories WHERE "CompanyId"=company_id AND "IsActive" AND "Name" NOT IN ('Vacuna','Cerdo','Pollos y aves','Congelados','Almacén','Bebidas','Verdulería')) THEN RAISE EXCEPTION 'Unexpected active category: review instead of guessing'; END IF;
  IF EXISTS (SELECT 1 FROM rustica_demo_catalog s JOIN catalog_pricing.products p ON p."CompanyId"=company_id AND p."Id"=md5('rustica-demo-product:'||s.code)::uuid WHERE p."Id"<>md5('rustica-demo-product:'||s.code)::uuid OR p."Name"<>s.product_name OR p."SaleMode"<>s.sale_mode OR p."Unit"<>s.unit_name OR p."NormalizedCode" NOT IN (upper(s.code),s.scale_plu)) THEN RAISE EXCEPTION 'Existing product differs from seed identity'; END IF;
  IF EXISTS (SELECT 1 FROM rustica_demo_catalog s JOIN catalog_pricing.products p ON p."CompanyId"=company_id AND p."ScalePlu"=s.scale_plu WHERE p."Id"<>md5('rustica-demo-product:'||s.code)::uuid) THEN RAISE EXCEPTION 'PLU conflict'; END IF;
  IF EXISTS (SELECT 1 FROM rustica_demo_catalog s JOIN catalog_pricing.product_codes pc ON pc."CompanyId"=company_id AND pc."NormalizedCode"=s.ean WHERE pc."ProductId"<>md5('rustica-demo-product:'||s.code)::uuid) THEN RAISE EXCEPTION 'EAN belongs to another product'; END IF;
  -- Codes may have been unified with the unchanged ScalePlu by the later lab correction.
  IF EXISTS (SELECT 1 FROM rustica_demo_catalog s JOIN catalog_pricing.products p ON p."CompanyId"=company_id AND p."NormalizedCode"=upper(s.code) WHERE p."Id"<>md5('rustica-demo-product:'||s.code)::uuid) THEN RAISE EXCEPTION 'Legacy code belongs to another product'; END IF;
  INSERT INTO catalog_pricing.products("Id","CompanyId","CategoryId","Code","NormalizedCode","Name","Unit","SaleMode","Cost","IsActive","AllowSaleWithoutStock","ScalePlu") SELECT md5('rustica-demo-product:'||s.code)::uuid,company_id,c."Id",s.code,upper(s.code),s.product_name,s.unit_name,s.sale_mode,NULL,TRUE,FALSE,s.scale_plu FROM rustica_demo_catalog s JOIN catalog_pricing.categories c ON c."CompanyId"=company_id AND c."Name"=s.category_name ON CONFLICT ("Id") DO NOTHING;
  INSERT INTO catalog_pricing.product_codes("ProductId","NormalizedCode","CompanyId","Code","IsActive","Kind") SELECT md5('rustica-demo-product:'||s.code)::uuid,upper(c.code),company_id,c.code,TRUE,'SaleAlternative' FROM rustica_demo_catalog s CROSS JOIN LATERAL (SELECT s.code AS code UNION ALL SELECT s.ean WHERE s.ean IS NOT NULL) c ON CONFLICT ("ProductId","NormalizedCode") DO NOTHING;
  INSERT INTO catalog_pricing.product_prices("Id","CompanyId","PriceListId","ProductId","Amount","EffectiveFromUtc","EffectiveToUtc","ChangedByUserId") SELECT md5('rustica-demo-price-20261207:'||s.code)::uuid,company_id,list_id,md5('rustica-demo-product:'||s.code)::uuid,s.amount,clock_timestamp(),NULL,actor_id FROM rustica_demo_catalog s WHERE NOT EXISTS (SELECT 1 FROM catalog_pricing.product_prices pp WHERE pp."CompanyId"=company_id AND pp."PriceListId"=list_id AND pp."ProductId"=md5('rustica-demo-product:'||s.code)::uuid);
  WITH added AS (INSERT INTO inventory.branch_inventory("CompanyId","BranchId","ProductId","OnHand","Reserved") SELECT company_id,branch_id,md5('rustica-demo-product:'||s.code)::uuid,s.opening_stock,0 FROM rustica_demo_catalog s ON CONFLICT ("CompanyId","BranchId","ProductId") DO NOTHING RETURNING "ProductId","OnHand") INSERT INTO inventory.inventory_movements("Id","CompanyId","BranchId","ProductId","UserId","OperationId","Kind","QuantityDelta","Reason","CreatedAtUtc") SELECT md5('rustica-demo-opening:'||a."ProductId"::text)::uuid,company_id,branch_id,a."ProductId",actor_id,md5('rustica-demo-opening-op:'||a."ProductId"::text)::uuid,0,a."OnHand",'Stock ficticio de demo polirrubro 07/12/2026; no es compra ni existencia comercial',clock_timestamp() FROM added a;
  IF (SELECT count(*) FROM catalog_pricing.products p JOIN rustica_demo_catalog s ON p."CompanyId"=company_id AND p."Id"=md5('rustica-demo-product:'||s.code)::uuid)<>13 THEN RAISE EXCEPTION 'Expected 13 expansion products'; END IF;
  IF (SELECT count(*) FROM catalog_pricing.product_codes pc JOIN rustica_demo_catalog s ON pc."CompanyId"=company_id AND pc."NormalizedCode"=s.ean AND pc."IsActive")<>6 THEN RAISE EXCEPTION 'Expected 6 commercial EANs'; END IF;
  IF (SELECT count(*) FROM rustica_demo_catalog s JOIN catalog_pricing.products p ON p."CompanyId"=company_id AND p."Id"=md5('rustica-demo-product:'||s.code)::uuid JOIN catalog_pricing.categories c ON c."Id"=p."CategoryId" AND c."Name"=s.category_name AND c."IsActive" JOIN catalog_pricing.product_prices pp ON pp."ProductId"=p."Id" AND pp."PriceListId"=list_id AND pp."EffectiveToUtc" IS NULL AND pp."Amount"=s.amount JOIN inventory.branch_inventory bi ON bi."ProductId"=p."Id" AND bi."BranchId"=branch_id WHERE p."IsActive" AND p."ScalePlu"=s.scale_plu AND p."Cost" IS NULL AND NOT p."AllowSaleWithoutStock")<>13 THEN RAISE EXCEPTION 'Expansion category/price/stock validation failed'; END IF;
END $seed$;
SELECT c."Name",count(p."Id") FILTER(WHERE p."IsActive") AS active_products FROM catalog_pricing.categories c LEFT JOIN catalog_pricing.products p ON p."CategoryId"=c."Id" AND p."CompanyId"=c."CompanyId" WHERE c."CompanyId"='102ee262-53e1-48ed-9756-7c2c84bccb44' AND c."IsActive" GROUP BY c."Name" ORDER BY c."Name";
COMMIT;
