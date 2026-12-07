-- La Rustica lab: assign only missing, researched VAT rules. No changes to prices.
-- Provenance: tools/data/rustica-iva-review-20261207.json
\set ON_ERROR_STOP on
BEGIN ISOLATION LEVEL SERIALIZABLE;
SET LOCAL lock_timeout='5s';
LOCK TABLE catalog_pricing.product_tax_rules IN SHARE ROW EXCLUSIVE MODE;
DO $guard$ BEGIN
 IF current_database()<>'carnicerias_test_visual' THEN RAISE EXCEPTION 'Wrong lab database'; END IF;
 IF NOT EXISTS(SELECT 1 FROM platform_access.companies WHERE "Id"='102ee262-53e1-48ed-9756-7c2c84bccb44' AND "Name"='Carniceria Rustica SRL' AND "IsActive") THEN RAISE EXCEPTION 'Wrong company'; END IF;
END $guard$;
CREATE TEMP TABLE rustica_vat_review(product_id uuid PRIMARY KEY,code text UNIQUE,product_name text,rate_percent numeric(5,2),tax_id uuid) ON COMMIT DROP;
INSERT INTO rustica_vat_review VALUES
('8e2be625-8819-7e73-a41d-06bc2c4aefa1','50000','Asado Del Centro  Novillito',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('7b802763-ee38-e7e3-8902-78cabb088922','50001','Picada Especial',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('3876ad7b-d9ed-b2b8-84c9-6f79b78966c7','50002','Picada Comun Novillito',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('5a8fd5ad-56b7-906d-69b6-9e5a8c894a48','50003','Vacio De Cerdo',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('e56f8621-e43c-ccd1-10e2-03106471488f','50004','Solomillo De Cerdo Fresco',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('49d47d9b-d657-2c8e-a758-5a95a36803b1','50005','Pechito De Cerdo Fresco',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('94f22027-3815-6658-fe74-9001a68b60c0','50006','Milanesa De Cerdo Rebozada',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('b1f20f3a-a5cc-b6ab-56f3-7b138b317a95','50007','Bondiola de Cerdo Fresca',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('e8ae8824-1d96-80ca-a315-aa41d3d5518b','50008','Matambrito de Cerdo Fresco',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('89a4541b-7222-84c9-27b8-64f0b42ed39c','50009','Churrasquito De Cerdo Fresco',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('aacddf9f-3938-7c2f-a244-a57af55d3ce4','50010','Carne Picada de Cerdo 500 Grs',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('4f5377af-c1c2-1f75-d757-306f2c2b702b','50011','Milanesas de Pollo',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('79eff48b-ab1a-fd99-761f-b49937eb52bb','50012','Pollo Parrillero',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('0f9fa2b3-b2c1-c4ff-da23-25c81b140ea9','50013','Medallon De Pollo',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('0c63c36e-f4b6-3dfa-1cd9-464931b6615f','50014','Muslo De Pollo Cristal',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('e9aa8619-8202-43c4-70b7-c32445444bac','50015','Suprema De Pollo Granel Fresca',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('f4f3d6bd-bdff-b8c3-fa35-6908d640c96f','50016','Mc Cain - Papas Fritas Corte Tradicional X 400 Gr',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('8ffb84b3-dab3-7f44-1934-2b6c3977f9e1','50017','Filet Merluza Rebozada X 1 Kg Grangys',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('396e9ae0-3357-0571-9a32-bed1de4f4ce1','50018','Arvejas Congeladas 350 Grs Green Life',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('c579c874-f48e-3878-fb6e-fc29ec9b6ed6','50019','Espinaca Supercongelada 400 Grs Lucchetti',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('8ca43b07-7d32-eabd-a440-a0ecd11709f9','50020','Hamburguesas Paty De Carne 4 U - 480 Gr',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('f416b501-11f4-6643-d491-512969962d6a','50021','Nuggets de Pollo 720 Grs Sadia',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('0513ab0a-7ec3-02d4-7b5c-a17ade8c60cf','50022','Nuggets de Pollo 400 Grs Swift',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('1be63a39-aee8-d574-4bfb-c896ab3d0e89','50023','Supremas de Pollo Rebozadas 480 Grs Sadia',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('ec4188ad-2832-233b-02ec-34dc5217cf91','50024','Arroz Ala Grano Largo Fino - 1 Kg',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('18259c7a-c189-35d4-7ffe-980677c28249','50025','Arroz Ala Doble 500 Gr',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('720b7a0a-a3e5-b482-6c02-90ea23697c99','50026','Fideos Lucchetti Foratini X500g',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('7736c7b8-2a4f-63dd-f88c-b2ea7f6e119e','50027','Fideos Guiser Lucchetti Tirabuzon 500gr',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('01827570-e54c-1a6e-888c-c48fe172c799','50028','Fideos Guiser Lucchetti Spaghetti 500gr',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('24b94ff1-1f4f-4ab0-da39-1e519030f638','50029','Aceite De Girasol 900 Ml Cocinero',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('f9ec0e9c-14ef-3e02-418e-c27880a73eaa','50030','Aceite De Girasol Cocinero 1.5 L',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('0708865b-5b51-e447-0d40-91d96b5747d8','50031','Yerba Mate Suave Playadito 500 Gr',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('eecd582f-23ea-86e8-e062-27c39f4c3c99','50032','Yerba Mate Suave 1 Kg Playadito',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('8a293cec-dfec-9793-e9fb-1ee57071dd2a','50033','Azúcar Molida 1 Kg Ledesma',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('06e39c07-6ab5-652b-13e2-49a7ebd55578','50034','Harina 0000 Morixe 1 Kg',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('cdfc4f55-7872-8e4c-03fe-17f0e634f49b','50038','Crema La Serenisima Batir 330ml',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('bb71dcee-501e-2a5d-64c3-d91e4ad1da4b','50039','Dulce De Leche La Serenisima Clasico 400g',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('c47bfede-2c38-9700-f95d-e7c26532f538','50040','Jamon Cocido Fetas Finas 200 Grs Paladini',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('33a7b18d-298f-5eab-58e6-03a134599e11','50041','Jamón Cocido Premium Feteado 150 Grs Paladini',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('f6e8b31c-f214-27e6-f697-d84b5ccb5f4b','50042','Carbón Premium Las Brasas X 4kgs',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('51efabd9-f20d-9548-7c33-d4b84e9f46fe','50043','Sal Dos Anclas Gruesa 500gr',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('97ae95ad-58e8-3c29-4f55-80d6213e1eac','50044','Sal Fina Dos Anclas 500 Gr',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('92558157-7a97-d3f0-9b34-5069504ef187','50045','Queso Cremon Cremoso La Serenisima Fraccionado Aprox 1 Kg',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('52d5f335-27bd-2609-10b9-356adf3e4a90','50046','Gaseosa Coca-cola Sabor Original 2.25 L',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('94da2068-3ce4-567f-9738-061a98ab3ca9','50047','Gaseosa Sprite Lima-limón 2,25 Lt',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('962ed790-a586-a657-b936-178ff3f185ef','50048','Gaseosa Cola Sin Azúcar 1.75 Lts Coca Cola',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('bae2b800-3256-0116-a4bd-25eccf5bfc38','50049','Gaseosa Schweppes Tónica 1.5 L',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('6cb7aa1e-c3f3-9ef1-6cb4-981d60aa6ca1','50050','Agua Sin Gas Villavicencio 2 L',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('aab23b87-8884-a350-726a-4a50ea45f0da','50051','Agua Villavicencio Con Gas 1.5lt',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('32187d1a-8e64-9fc8-ea22-eb74cdc24497','50052','Agua Mineral Sin Gas 500 Ml Villavicencio',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('25130ff3-5ca1-4e34-1966-9731c75ae011','50053','Agua Villavicencio Pet Sin Gas 750 Ml',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('4be9f49b-ddff-6c83-d6a7-9aba2bb584e6','50054','Cerveza Quilmes Clasica 710cc',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('e1bad078-453b-c2b9-eaa6-d02495592cd0','50055','Vino Tinto Clásico 750 Cc Toro',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('c87d2a09-e887-068a-447a-e7ae5020f957','50056','Vino Blanco 1 Lts Toro',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('75605ac7-bbe3-1b83-2d64-cb151443992a','50057','Saborizada Aquarius Manzana 2.25lt',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('a154e806-9065-de4c-5f81-0877929895e8','50058','Papa Cepillada Granel Por Kg',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('df335842-9c59-ab8b-f1cd-13c1e0d13cab','50059','Tomate Perita Por Kg',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('d4fcead2-2ec4-9961-2c1f-e8953fb78ac2','50060','Cebolla Superior Por Kg',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('36fd813a-e1ad-4ae6-7dfd-bc5789584fb3','50061','Zanahoria Por Kg',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('ef8c8b3b-ce46-4d20-aee6-159cd4d06ac2','50062','Manzana Roja Por Kg',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('827e318a-b6dd-49d3-729f-15932c784b79','50063','Banana Ecuador X Kg',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('5e1e1155-be26-c612-8fce-f940efa259c1','50064','Lechuga Capuchina Por Kg',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('072e055a-ba29-cd9d-87ef-c525d77b680d','50065','Zapallo Inglés Por Kg',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('40854fbb-ead1-0a3e-ef7e-67353a31d2a4','50066','Cebolla De Verdeo Por U',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('e61d2d4e-1320-eb3f-5152-bf58a273e110','50067','Huevos Blancos 12 Un',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('dca44088-ea4d-a45b-6d8f-f069afd7c2fb','50068','Huevos Blancos 6 Un',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('772718af-4267-a480-bc69-4ef5371c17e0','50069','Huevos Blancos 30 Un Maxima',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('34d49baf-c681-a759-eeac-6e97edf562aa','50070','Queso Gruyere Horma x 1 Kg La Quesera',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('8ffe0eda-f91d-eca1-ae06-100f1b6675fd','50071','Vino Alma Mora Malbec 750cc',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('a754556c-1f77-d1d1-0618-2b63ebfd797c','50072','Vino Malbec 750 Cc Killka',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('d1272892-e8f2-5cdd-af07-bde791bd096e','50073','Vino Cabernet Sauvignon 750 Ml Benjamin',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('4e0c2395-6d24-464d-a897-7a624a5477da','50074','Vino Chardonnay 750 Cc Santa Julia',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('2e59887f-c9c9-01e2-70c0-519ec26cfa71','50075','Vino Sauvignon Blanc X 750 Cc Alambrado',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('2fdb3505-fb4a-af57-813c-dabc7b796578','50076','Vino Rosado Malbec 750 Cc La Linda',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('618ec3d5-e543-be78-7abf-df77a8794228','50077','Naranja Ombligo Elegida Por Kg',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('a35215eb-daa4-7517-9cf4-d35814297036','50078','Mandarina Murcot Por Kg',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('5562a0d9-cb92-7e38-1436-d13ba2ec9341','50079','Limón X Kg',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('8f5f8574-99df-a48a-9184-33724090f516','50080','Pera Packhan Elegida Por Kg',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('bf992283-cbda-0b70-0c0b-acb0860da8e5','50081','Zapallo Coreano Dulce Por Kg',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3'),
('ed09c188-166f-06ae-e10b-1d10631c6e83','50082','Repollo Blanco Por Kg',10.5,'ede1b79b-575c-490d-bb76-550f503d73d3');
DO $apply$
DECLARE company_id CONSTANT uuid := '102ee262-53e1-48ed-9756-7c2c84bccb44'; actor_id uuid; effective_at timestamptz := clock_timestamp();
BEGIN
 SELECT "Id" INTO STRICT actor_id FROM platform_access.users WHERE "CompanyId"=company_id AND "Username"='rustica-admin' AND "IsActive";
 IF (SELECT count(*) FROM rustica_vat_review s JOIN catalog_pricing.products p ON p."Id"=s.product_id AND p."CompanyId"=company_id AND p."Code"=s.code AND p."Name"=s.product_name AND p."IsActive")<>80 THEN RAISE EXCEPTION 'Product identity changed'; END IF;
 IF (SELECT count(*) FROM rustica_vat_review s JOIN catalog_pricing.tax_catalog_entries t ON t."Id"=s.tax_id AND t."CompanyId"=company_id AND t."Kind"=0 AND t."RatePercent"=s.rate_percent AND t."IsActive")<>80 THEN RAISE EXCEPTION 'VAT catalog mismatch'; END IF;
 IF EXISTS(SELECT 1 FROM rustica_vat_review s JOIN catalog_pricing.product_tax_rules r ON r."CompanyId"=company_id AND r."ProductId"=s.product_id AND r."EffectiveToUtc" IS NULL WHERE r."Treatment"<>0 OR r."RatePercent"<>s.rate_percent OR r."TaxCatalogEntryId" IS DISTINCT FROM s.tax_id OR r."EffectiveFromUtc">effective_at) THEN RAISE EXCEPTION 'An existing VAT assignment differs; do not overwrite'; END IF;
 INSERT INTO catalog_pricing.product_tax_rules("Id","CompanyId","ProductId","Treatment","RatePercent","TaxCatalogEntryId","ChangedByUserId","EffectiveFromUtc","EffectiveToUtc") SELECT md5('rustica-iva-review-20261207:'||s.product_id::text)::uuid,company_id,s.product_id,0,s.rate_percent,s.tax_id,actor_id,effective_at,NULL FROM rustica_vat_review s WHERE NOT EXISTS(SELECT 1 FROM catalog_pricing.product_tax_rules r WHERE r."CompanyId"=company_id AND r."ProductId"=s.product_id AND r."EffectiveToUtc" IS NULL);
 IF (SELECT count(*) FROM rustica_vat_review s JOIN catalog_pricing.product_tax_rules r ON r."CompanyId"=company_id AND r."ProductId"=s.product_id AND r."Treatment"=0 AND r."RatePercent"=s.rate_percent AND r."TaxCatalogEntryId"=s.tax_id AND r."EffectiveToUtc" IS NULL AND r."EffectiveFromUtc"<=clock_timestamp())<>80 THEN RAISE EXCEPTION 'VAT assignment verification failed'; END IF;
END $apply$;
SELECT r."RatePercent",count(*) FROM catalog_pricing.products p JOIN catalog_pricing.product_tax_rules r ON r."ProductId"=p."Id" AND r."CompanyId"=p."CompanyId" AND r."EffectiveToUtc" IS NULL AND r."EffectiveFromUtc"<=clock_timestamp() WHERE p."CompanyId"='102ee262-53e1-48ed-9756-7c2c84bccb44' AND p."IsActive" GROUP BY r."RatePercent" ORDER BY r."RatePercent";
COMMIT;
