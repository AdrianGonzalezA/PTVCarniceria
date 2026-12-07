-- La Rustica lab: provisional VAT 21% for three pending items, explicitly requested by user.
-- This is a demo configuration, NOT a verified legal classification. Prices unchanged.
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
('7961d7f6-cd37-4923-b5b8-ad2a3f91c9cf','50035','Harina Leudante Morixe 1 Kg',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('fa170850-91a1-53b7-3073-ea1a805945b3','50036','Leche La Serenisima Entera Bot 1l',21,'1a156ff1-0797-4250-bca9-a4e43715c433'),
('bd98639c-2c4e-808c-189a-e1f287a09f99','50037','Leche La Serenisima Liviana Bot 1l',21,'1a156ff1-0797-4250-bca9-a4e43715c433');
DO $apply$
DECLARE company_id CONSTANT uuid := '102ee262-53e1-48ed-9756-7c2c84bccb44'; actor_id uuid; effective_at timestamptz := clock_timestamp();
BEGIN
 SELECT "Id" INTO STRICT actor_id FROM platform_access.users WHERE "CompanyId"=company_id AND "Username"='rustica-admin' AND "IsActive";
 IF (SELECT count(*) FROM rustica_vat_review s JOIN catalog_pricing.products p ON p."Id"=s.product_id AND p."CompanyId"=company_id AND p."Code"=s.code AND p."Name"=s.product_name AND p."IsActive")<>3 THEN RAISE EXCEPTION 'Product identity changed'; END IF;
 IF (SELECT count(*) FROM rustica_vat_review s JOIN catalog_pricing.tax_catalog_entries t ON t."Id"=s.tax_id AND t."CompanyId"=company_id AND t."Kind"=0 AND t."RatePercent"=s.rate_percent AND t."IsActive")<>3 THEN RAISE EXCEPTION 'VAT catalog mismatch'; END IF;
 IF EXISTS(SELECT 1 FROM rustica_vat_review s JOIN catalog_pricing.product_tax_rules r ON r."CompanyId"=company_id AND r."ProductId"=s.product_id AND r."EffectiveToUtc" IS NULL WHERE r."Treatment"<>0 OR r."RatePercent"<>s.rate_percent OR r."TaxCatalogEntryId" IS DISTINCT FROM s.tax_id OR r."EffectiveFromUtc">effective_at) THEN RAISE EXCEPTION 'An existing VAT assignment differs; do not overwrite'; END IF;
 INSERT INTO catalog_pricing.product_tax_rules("Id","CompanyId","ProductId","Treatment","RatePercent","TaxCatalogEntryId","ChangedByUserId","EffectiveFromUtc","EffectiveToUtc") SELECT md5('rustica-iva-review-20261207:'||s.product_id::text)::uuid,company_id,s.product_id,0,s.rate_percent,s.tax_id,actor_id,effective_at,NULL FROM rustica_vat_review s WHERE NOT EXISTS(SELECT 1 FROM catalog_pricing.product_tax_rules r WHERE r."CompanyId"=company_id AND r."ProductId"=s.product_id AND r."EffectiveToUtc" IS NULL);
 IF (SELECT count(*) FROM rustica_vat_review s JOIN catalog_pricing.product_tax_rules r ON r."CompanyId"=company_id AND r."ProductId"=s.product_id AND r."Treatment"=0 AND r."RatePercent"=s.rate_percent AND r."TaxCatalogEntryId"=s.tax_id AND r."EffectiveToUtc" IS NULL AND r."EffectiveFromUtc"<=clock_timestamp())<>3 THEN RAISE EXCEPTION 'VAT assignment verification failed'; END IF;
END $apply$;
SELECT r."RatePercent",count(*) FROM catalog_pricing.products p JOIN catalog_pricing.product_tax_rules r ON r."ProductId"=p."Id" AND r."CompanyId"=p."CompanyId" AND r."EffectiveToUtc" IS NULL AND r."EffectiveFromUtc"<=clock_timestamp() WHERE p."CompanyId"='102ee262-53e1-48ed-9756-7c2c84bccb44' AND p."IsActive" GROUP BY r."RatePercent" ORDER BY r."RatePercent";
COMMIT;
