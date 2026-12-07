-- La Rustica demo catalog, observed 2026-12-07. Laboratory only.
-- Provenance: tools/data/rustica-demo-catalog-20261207.json. Prices are ARS/kg or ARS/package.
-- Adds demo stock once; leaves existing prices, reservations, sales and fiscal rules intact.
\set ON_ERROR_STOP on
BEGIN ISOLATION LEVEL SERIALIZABLE;
SET LOCAL lock_timeout = '5s';
SELECT pg_advisory_xact_lock(hashtextextended('rustica-demo-catalog-20261207', 0));
DO $guard$ BEGIN
  IF current_database() <> 'carnicerias_test_visual' THEN RAISE EXCEPTION 'Only the authorized lab database is allowed'; END IF;
  IF NOT EXISTS (SELECT 1 FROM platform_access.companies c JOIN platform_access.branches b ON b."CompanyId"=c."Id" WHERE c."Id"='102ee262-53e1-48ed-9756-7c2c84bccb44' AND b."Id"='0d5723bb-ac42-4f69-ab3a-4a23591abdf2' AND c."Name"='Carniceria Rustica SRL' AND c."IsActive" AND b."IsActive") THEN RAISE EXCEPTION 'La Rustica / Alta Cordoba identity mismatch'; END IF;
  IF NOT EXISTS (SELECT 1 FROM catalog_pricing.price_lists WHERE "CompanyId"='102ee262-53e1-48ed-9756-7c2c84bccb44' AND "Name"='Mostrador' AND "IsActive") THEN RAISE EXCEPTION 'Active Mostrador price list missing'; END IF;
END $guard$;
CREATE TEMP TABLE rustica_demo_catalog(category_name text, code text PRIMARY KEY, product_name text, unit_name text, sale_mode integer, amount numeric(12,2), opening_stock numeric(12,3), scale_plu text UNIQUE, ean text UNIQUE) ON COMMIT DROP;
INSERT INTO rustica_demo_catalog VALUES
    ('Vacuna', 'RD-323274', 'Asado Del Centro  Novillito', 'kg', 0, 19965.00, 50, '50000', NULL),
    ('Vacuna', 'RD-323276', 'Picada Especial', 'kg', 0, 12999.00, 50, '50001', NULL),
    ('Vacuna', 'RD-348327', 'Picada Comun Novillito', 'kg', 0, 9169.00, 50, '50002', NULL),
    ('Cerdo', 'RD-29665', 'Vacio De Cerdo', 'kg', 0, 18349.00, 50, '50003', NULL),
    ('Cerdo', 'RD-33766', 'Solomillo De Cerdo Fresco', 'kg', 0, 17249.00, 50, '50004', NULL),
    ('Cerdo', 'RD-19397', 'Pechito De Cerdo Fresco', 'kg', 0, 7999.00, 50, '50005', NULL),
    ('Cerdo', 'RD-9011', 'Milanesa De Cerdo Rebozada', 'kg', 0, 14699.00, 50, '50006', NULL),
    ('Cerdo', 'RD-33956', 'Bondiola de Cerdo Fresca', 'kg', 0, 10599.00, 50, '50007', NULL),
    ('Cerdo', 'RD-33912', 'Matambrito de Cerdo Fresco', 'kg', 0, 19899.00, 50, '50008', NULL),
    ('Cerdo', 'RD-33536', 'Churrasquito De Cerdo Fresco', 'kg', 0, 16449.00, 50, '50009', NULL),
    ('Cerdo', 'RD-332744', 'Carne Picada de Cerdo 500 Grs', 'unidad', 1, 3990.00, 48, '50010', '7798140550587'),
    ('Pollos y aves', 'RD-4133', 'Milanesas de Pollo', 'kg', 0, 16199.00, 50, '50011', NULL),
    ('Pollos y aves', 'RD-36258', 'Pollo Parrillero', 'kg', 0, 5649.00, 50, '50012', NULL),
    ('Pollos y aves', 'RD-49242', 'Medallon De Pollo', 'kg', 0, 13990.00, 50, '50013', NULL),
    ('Pollos y aves', 'RD-332915', 'Muslo De Pollo Cristal', 'kg', 0, 10999.00, 50, '50014', NULL),
    ('Pollos y aves', 'RD-1642', 'Suprema De Pollo Granel Fresca', 'kg', 0, 12449.00, 50, '50015', NULL),
    ('Congelados', 'RD-109355', 'Mc Cain - Papas Fritas Corte Tradicional X 400 Gr', 'unidad', 1, 5350.00, 48, '50016', '7797906000700'),
    ('Congelados', 'RD-3078381', 'Filet Merluza Rebozada X 1 Kg Grangys', 'unidad', 1, 18990.00, 48, '50017', '7798068288142'),
    ('Congelados', 'RD-412581', 'Arvejas Congeladas 350 Grs Green Life', 'unidad', 1, 4600.00, 48, '50018', '7790670052609'),
    ('Congelados', 'RD-396595', 'Espinaca Supercongelada 400 Grs Lucchetti', 'unidad', 1, 4150.00, 48, '50019', '7790070036315'),
    ('Congelados', 'RD-17722', 'Hamburguesas Paty De Carne 4 U - 480 Gr', 'unidad', 1, 16400.00, 48, '50020', '7790670050605'),
    ('Congelados', 'RD-341471', 'Nuggets de Pollo 720 Grs Sadia', 'unidad', 1, 14900.00, 48, '50021', '7891515547066'),
    ('Congelados', 'RD-3073181', 'Nuggets de Pollo 400 Grs Swift', 'unidad', 1, 8100.00, 48, '50022', '7790360982445'),
    ('Congelados', 'RD-390129', 'Supremas de Pollo Rebozadas 480 Grs Sadia', 'unidad', 1, 10100.00, 48, '50023', '7891515575014'),
    ('Almacén', 'RD-5506', 'Arroz Ala Grano Largo Fino - 1 Kg', 'unidad', 1, 2249.00, 48, '50024', '7791120031557'),
    ('Almacén', 'RD-15985', 'Arroz Ala Doble 500 Gr', 'unidad', 1, 2200.00, 48, '50025', '7791120021565'),
    ('Almacén', 'RD-411345', 'Fideos Lucchetti Foratini X500g', 'unidad', 1, 1950.00, 48, '50026', '7790070336392'),
    ('Almacén', 'RD-407478', 'Fideos Guiser Lucchetti Tirabuzon 500gr', 'unidad', 1, 2000.00, 48, '50027', '7790070336026'),
    ('Almacén', 'RD-411356', 'Fideos Guiser Lucchetti Spaghetti 500gr', 'unidad', 1, 2000.00, 48, '50028', '7790070336385'),
    ('Almacén', 'RD-34719', 'Aceite De Girasol 900 Ml Cocinero', 'unidad', 1, 4650.00, 48, '50029', '7790070012050'),
    ('Almacén', 'RD-4251', 'Aceite De Girasol Cocinero 1.5 L', 'unidad', 1, 7350.00, 48, '50030', '7790060023684'),
    ('Almacén', 'RD-316570', 'Yerba Mate Suave Playadito 500 Gr', 'unidad', 1, 2791.00, 48, '50031', '7793704000911'),
    ('Almacén', 'RD-316566', 'Yerba Mate Suave 1 Kg Playadito', 'unidad', 1, 5208.00, 48, '50032', '7793704000928'),
    ('Almacén', 'RD-3065740', 'Azúcar Molida 1 Kg Ledesma', 'unidad', 1, 1762.00, 48, '50033', '7792540250450'),
    ('Almacén', 'RD-211762', 'Harina 0000 Morixe 1 Kg', 'unidad', 1, 1650.00, 48, '50034', '7790199000020'),
    ('Almacén', 'RD-211858', 'Harina Leudante Morixe 1 Kg', 'unidad', 1, 2050.00, 48, '50035', '7790199000051'),
    ('Almacén', 'RD-300227', 'Leche La Serenisima Entera Bot 1l', 'unidad', 1, 3400.00, 48, '50036', '7790742335500'),
    ('Almacén', 'RD-300228', 'Leche La Serenisima Liviana Bot 1l', 'unidad', 1, 3400.00, 48, '50037', '7790742335609'),
    ('Almacén', 'RD-293966', 'Crema La Serenisima Batir 330ml', 'unidad', 1, 6000.00, 48, '50038', '7790742141101'),
    ('Almacén', 'RD-323305', 'Dulce De Leche La Serenisima Clasico 400g', 'unidad', 1, 4500.00, 48, '50039', '7790742625304'),
    ('Almacén', 'RD-340216', 'Jamon Cocido Fetas Finas 200 Grs Paladini', 'unidad', 1, 9390.00, 48, '50040', '7790079022593'),
    ('Almacén', 'RD-302370', 'Jamón Cocido Premium Feteado 150 Grs Paladini', 'unidad', 1, 6690.00, 48, '50041', '7790079021619'),
    ('Almacén', 'RD-320761', 'Carbón Premium Las Brasas X 4kgs', 'unidad', 1, 9999.00, 48, '50042', '7798016338387'),
    ('Almacén', 'RD-3090001', 'Sal Dos Anclas Gruesa 500gr', 'unidad', 1, 1600.00, 48, '50043', '7792900613079'),
    ('Almacén', 'RD-26997', 'Sal Fina Dos Anclas 500 Gr', 'unidad', 1, 1700.00, 48, '50044', '7792900000428'),
    ('Almacén', 'RD-23057', 'Queso Cremon Cremoso La Serenisima Fraccionado Aprox 1 Kg', 'kg', 0, 17900.00, 50, '50045', NULL),
    ('Bebidas', 'RD-5614', 'Gaseosa Coca-cola Sabor Original 2.25 L', 'unidad', 1, 6350.00, 48, '50046', '7790895000997'),
    ('Bebidas', 'RD-5527', 'Gaseosa Sprite Lima-limón 2,25 Lt', 'unidad', 1, 6350.00, 48, '50047', '7790895001000'),
    ('Bebidas', 'RD-270147', 'Gaseosa Cola Sin Azúcar 1.75 Lts Coca Cola', 'unidad', 1, 5650.00, 48, '50048', '7790895012259'),
    ('Bebidas', 'RD-8824', 'Gaseosa Schweppes Tónica 1.5 L', 'unidad', 1, 5250.00, 48, '50049', '7790895006715'),
    ('Bebidas', 'RD-410005', 'Agua Sin Gas Villavicencio 2 L', 'unidad', 1, 3400.00, 48, '50050', '7799155000197'),
    ('Bebidas', 'RD-410011', 'Agua Villavicencio Con Gas 1.5lt', 'unidad', 1, 3500.00, 48, '50051', '7799155000210'),
    ('Bebidas', 'RD-410009', 'Agua Mineral Sin Gas 500 Ml Villavicencio', 'unidad', 1, 2300.00, 48, '50052', '7799155000173'),
    ('Bebidas', 'RD-242331', 'Agua Villavicencio Pet Sin Gas 750 Ml', 'unidad', 1, 2850.00, 48, '50053', '7790315058201'),
    ('Bebidas', 'RD-1372433', 'Cerveza Quilmes Clasica 710cc', 'unidad', 1, 3830.00, 48, '50054', '7792798014835'),
    ('Bebidas', 'RD-321618', 'Vino Tinto Clásico 750 Cc Toro', 'unidad', 1, 3150.00, 48, '50055', '7790314003226'),
    ('Bebidas', 'RD-336571', 'Vino Blanco 1 Lts Toro', 'unidad', 1, 2100.00, 48, '50056', '7790314063848'),
    ('Bebidas', 'RD-277931', 'Saborizada Aquarius Manzana 2.25lt', 'unidad', 1, 4300.00, 48, '50057', '7790895003301'),
    ('Verdulería', 'RD-5152', 'Papa Cepillada Granel Por Kg', 'kg', 0, 2199.00, 50, '50058', NULL),
    ('Verdulería', 'RD-170146', 'Tomate Perita Por Kg', 'kg', 0, 7299.00, 50, '50059', NULL),
    ('Verdulería', 'RD-170145', 'Cebolla Superior Por Kg', 'kg', 0, 1899.00, 50, '50060', NULL),
    ('Verdulería', 'RD-9982', 'Zanahoria Por Kg', 'kg', 0, 1499.00, 50, '50061', NULL),
    ('Verdulería', 'RD-13018', 'Manzana Roja Por Kg', 'kg', 0, 3899.00, 50, '50062', NULL),
    ('Verdulería', 'RD-12978', 'Banana Ecuador X Kg', 'kg', 0, 3599.00, 50, '50063', NULL),
    ('Verdulería', 'RD-12999', 'Lechuga Capuchina Por Kg', 'kg', 0, 2499.00, 50, '50064', NULL),
    ('Verdulería', 'RD-4531', 'Zapallo Inglés Por Kg', 'kg', 0, 2999.00, 50, '50065', NULL),
    ('Verdulería', 'RD-21602', 'Cebolla De Verdeo Por U', 'unidad', 1, 1899.00, 48, '50066', '7795254526439'),
    ('Verdulería', 'RD-311718', 'Huevos Blancos 12 Un', 'unidad', 1, 4810.00, 48, '50067', '7790147547591'),
    ('Verdulería', 'RD-311712', 'Huevos Blancos 6 Un', 'unidad', 1, 2430.00, 48, '50068', '7790147547577'),
    ('Verdulería', 'RD-311719', 'Huevos Blancos 30 Un Maxima', 'unidad', 1, 8900.00, 48, '50069', '7790147547607');
DO $seed$
DECLARE
  company_id CONSTANT uuid := '102ee262-53e1-48ed-9756-7c2c84bccb44';
  branch_id CONSTANT uuid := '0d5723bb-ac42-4f69-ab3a-4a23591abdf2';
  actor_id uuid; list_id uuid;
BEGIN
  SELECT "Id" INTO STRICT actor_id FROM platform_access.users WHERE "CompanyId"=company_id AND "Username"='rustica-admin' AND "IsActive";
  SELECT "Id" INTO STRICT list_id FROM catalog_pricing.price_lists WHERE "CompanyId"=company_id AND "Name"='Mostrador' AND "IsActive";
  IF NOT EXISTS (SELECT 1 FROM catalog_pricing.branch_price_lists WHERE "CompanyId"=company_id AND "BranchId"=branch_id AND "PriceListId"=list_id AND "IsActive") THEN RAISE EXCEPTION 'Mostrador is not enabled for Alta Cordoba'; END IF;
  -- Preserve original category IDs and their counting policies.
  UPDATE catalog_pricing.categories SET "Name"=CASE "Name" WHEN 'Vacuno' THEN 'Vacuna' WHEN 'Porcino' THEN 'Cerdo' WHEN 'Almacen' THEN 'Almacén' END WHERE "CompanyId"=company_id AND "Name" IN ('Vacuno','Porcino','Almacen');
  INSERT INTO catalog_pricing.categories("Id","CompanyId","Name","IsActive") SELECT md5('rustica-demo-category:'||name)::uuid,company_id,name,TRUE FROM (VALUES ('Vacuna'),('Cerdo'),('Pollos y aves'),('Congelados'),('Almacén'),('Bebidas'),('Verdulería')) v(name) ON CONFLICT ("CompanyId","Name") DO UPDATE SET "IsActive"=TRUE;
  UPDATE catalog_pricing.products p SET "CategoryId"=c."Id" FROM catalog_pricing.categories c WHERE p."CompanyId"=company_id AND c."CompanyId"=company_id AND c."Name"='Bebidas' AND p."Id"='413a7d78-62c1-4357-a515-48c5b902d189';
  UPDATE catalog_pricing.products p SET "CategoryId"=c."Id" FROM catalog_pricing.categories c, catalog_pricing.categories old WHERE p."CompanyId"=company_id AND c."CompanyId"=company_id AND c."Name"='Almacén' AND old."CompanyId"=company_id AND old."Name"='Otros' AND p."CategoryId"=old."Id";
  UPDATE catalog_pricing.categories SET "IsActive"=FALSE WHERE "CompanyId"=company_id AND "Name"='Otros';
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
  IF (SELECT count(*) FROM catalog_pricing.products p JOIN rustica_demo_catalog s ON p."CompanyId"=company_id AND p."Id"=md5('rustica-demo-product:'||s.code)::uuid)<>70 THEN RAISE EXCEPTION 'Expected 70 demo products'; END IF;
  IF (SELECT count(*) FROM catalog_pricing.product_codes pc JOIN rustica_demo_catalog s ON pc."CompanyId"=company_id AND pc."NormalizedCode"=s.ean AND pc."IsActive")<>46 THEN RAISE EXCEPTION 'Expected 46 commercial EANs'; END IF;
END $seed$;
SELECT c."Name",count(p."Id") FILTER(WHERE p."IsActive") AS active_products FROM catalog_pricing.categories c LEFT JOIN catalog_pricing.products p ON p."CategoryId"=c."Id" AND p."CompanyId"=c."CompanyId" WHERE c."CompanyId"='102ee262-53e1-48ed-9756-7c2c84bccb44' AND c."IsActive" GROUP BY c."Name" ORDER BY c."Name";
COMMIT;
