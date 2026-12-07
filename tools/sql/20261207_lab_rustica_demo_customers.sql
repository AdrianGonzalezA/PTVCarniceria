-- Laboratorio La Rústica. Veinte clientes ficticios, no consultados ni validados en ARCA.
-- Ejecutar únicamente en carnicerias_test_visual. Repetible sin sobrescribir fichas.
BEGIN;
SET LOCAL lock_timeout='5s';
LOCK TABLE customers_credit.customers IN SHARE ROW EXCLUSIVE MODE;
DO $guard$ BEGIN
 IF current_database()<>'carnicerias_test_visual' THEN RAISE EXCEPTION 'Base no autorizada'; END IF;
 IF NOT EXISTS(SELECT 1 FROM platform_access.companies WHERE "Id"='102ee262-53e1-48ed-9756-7c2c84bccb44') THEN RAISE EXCEPTION 'Empresa de demo ausente'; END IF;
END $guard$;
CREATE TEMP TABLE rustica_customer_seed (LIKE customers_credit.customers INCLUDING DEFAULTS) ON COMMIT DROP;
INSERT INTO rustica_customer_seed ("Id","CompanyId","Code","NormalizedCode","Name","IsActive","CreditEnabled","FiscalAddress","FiscalDocumentNumber","FiscalLocality","FiscalProvince","FiscalTaxStatus","Email","FiscalDocumentType","FiscalPostalCode","Phone","ProfileUpdatedAtUtc") VALUES
('021b8079-68af-4625-86b6-4d52c57fc569','102ee262-53e1-48ed-9756-7c2c84bccb44','DEMO-CF-01','DEMO-CF-01','Ana María Fernández (DEMO)',true,false,'Calle de Prueba 101','90001001','Córdoba','Córdoba',0,'cliente.demo01@example.invalid','DNI','5000','0000-000-0001',CURRENT_TIMESTAMP),
('ac547713-b015-46f3-939d-26bd577524ea','102ee262-53e1-48ed-9756-7c2c84bccb44','DEMO-CF-02','DEMO-CF-02','José Luis Pérez (DEMO)',true,false,'Calle de Prueba 102','90001002','Córdoba','Córdoba',0,'cliente.demo02@example.invalid','DNI','5000','0000-000-0002',CURRENT_TIMESTAMP),
('4cc8dba6-16a0-45a6-b814-6ab321c8b17d','102ee262-53e1-48ed-9756-7c2c84bccb44','DEMO-CF-03','DEMO-CF-03','Lucía Gómez (DEMO)',true,false,'Calle de Prueba 103','90001003','Córdoba','Córdoba',0,'cliente.demo03@example.invalid','DNI','5000','0000-000-0003',CURRENT_TIMESTAMP),
('5d90a141-d531-46a8-bc0f-82154a899950','102ee262-53e1-48ed-9756-7c2c84bccb44','DEMO-CF-04','DEMO-CF-04','Martín López (DEMO)',true,false,'Calle de Prueba 104','90001004','Córdoba','Córdoba',0,'cliente.demo04@example.invalid','DNI','5000','0000-000-0004',CURRENT_TIMESTAMP),
('6b700f1f-e7e2-4827-ab44-18a3e7fa37b4','102ee262-53e1-48ed-9756-7c2c84bccb44','DEMO-CF-05','DEMO-CF-05','Carolina Díaz (DEMO)',true,false,'Calle de Prueba 105','90001005','Córdoba','Córdoba',0,'cliente.demo05@example.invalid','DNI','5000','0000-000-0005',CURRENT_TIMESTAMP),
('cc7e0cf3-5ee6-4a94-be08-c599d883e55e','102ee262-53e1-48ed-9756-7c2c84bccb44','DEMO-RI-01','DEMO-RI-01','Distribuidora El Algarrobo S.R.L. (DEMO)',true,false,'Calle de Prueba 106','30999900069','Córdoba','Córdoba',1,'cliente.demo06@example.invalid','CUIT','5000','0000-000-0006',CURRENT_TIMESTAMP),
('57b6ee9e-2a46-4bbc-ab99-e8b8ebc165ea','102ee262-53e1-48ed-9756-7c2c84bccb44','DEMO-RI-02','DEMO-RI-02','Restaurante Los Aromos S.A. (DEMO)',true,false,'Calle de Prueba 107','30999900077','Córdoba','Córdoba',1,'cliente.demo07@example.invalid','CUIT','5000','0000-000-0007',CURRENT_TIMESTAMP),
('93d3e50f-8b4b-48d4-b6ff-a33fdf88b5f8','102ee262-53e1-48ed-9756-7c2c84bccb44','DEMO-RI-03','DEMO-RI-03','Comercial Sierra Clara S.R.L. (DEMO)',true,false,'Calle de Prueba 108','30999900085','Córdoba','Córdoba',1,'cliente.demo08@example.invalid','CUIT','5000','0000-000-0008',CURRENT_TIMESTAMP),
('864dd64d-2edf-4e7f-9769-5a1af57f97a3','102ee262-53e1-48ed-9756-7c2c84bccb44','DEMO-RI-04','DEMO-RI-04','Servicios Río Verde S.A. (DEMO)',true,false,'Calle de Prueba 109','30999900093','Córdoba','Córdoba',1,'cliente.demo09@example.invalid','CUIT','5000','0000-000-0009',CURRENT_TIMESTAMP),
('14fae5c0-0f6b-4f20-8dd9-4fd783e7ba0d','102ee262-53e1-48ed-9756-7c2c84bccb44','DEMO-RI-05','DEMO-RI-05','Alimentos La Cañada S.R.L. (DEMO)',true,false,'Calle de Prueba 110','30999900107','Córdoba','Córdoba',1,'cliente.demo10@example.invalid','CUIT','5000','0000-000-0010',CURRENT_TIMESTAMP),
('03a7b93b-1d14-4ef4-9246-c53aeca170c2','102ee262-53e1-48ed-9756-7c2c84bccb44','DEMO-MONO-01','DEMO-MONO-01','Mariana Suárez (DEMO)',true,false,'Calle de Prueba 111','20999900119','Córdoba','Córdoba',2,'cliente.demo11@example.invalid','CUIT','5000','0000-000-0011',CURRENT_TIMESTAMP),
('37904a39-9a88-40ae-8a5f-8e8304cd8946','102ee262-53e1-48ed-9756-7c2c84bccb44','DEMO-MONO-02','DEMO-MONO-02','Pablo Méndez (DEMO)',true,false,'Calle de Prueba 112','20999900128','Córdoba','Córdoba',2,'cliente.demo12@example.invalid','CUIT','5000','0000-000-0012',CURRENT_TIMESTAMP),
('38a0f455-93ea-4381-88d2-d913ecbdfdbb','102ee262-53e1-48ed-9756-7c2c84bccb44','DEMO-MONO-03','DEMO-MONO-03','Valentina Rojas (DEMO)',true,false,'Calle de Prueba 113','20999900136','Córdoba','Córdoba',2,'cliente.demo13@example.invalid','CUIT','5000','0000-000-0013',CURRENT_TIMESTAMP),
('8a3ceef8-bb0b-4d86-9590-53d6845837ce','102ee262-53e1-48ed-9756-7c2c84bccb44','DEMO-MONO-04','DEMO-MONO-04','Diego Acosta (DEMO)',true,false,'Calle de Prueba 114','20999900144','Córdoba','Córdoba',2,'cliente.demo14@example.invalid','CUIT','5000','0000-000-0014',CURRENT_TIMESTAMP),
('9eba221d-4974-46e8-97bc-f0db6fe09e76','102ee262-53e1-48ed-9756-7c2c84bccb44','DEMO-MONO-05','DEMO-MONO-05','Sofía Molina (DEMO)',true,false,'Calle de Prueba 115','20999900152','Córdoba','Córdoba',2,'cliente.demo15@example.invalid','CUIT','5000','0000-000-0015',CURRENT_TIMESTAMP),
('fad9330c-4835-4094-a37c-6cbdfb3e06f3','102ee262-53e1-48ed-9756-7c2c84bccb44','DEMO-EXE-01','DEMO-EXE-01','Asociación Civil Manos Unidas (DEMO)',true,false,'Calle de Prueba 116','30999900166','Córdoba','Córdoba',3,'cliente.demo16@example.invalid','CUIT','5000','0000-000-0016',CURRENT_TIMESTAMP),
('fb83a2dc-94ec-43dc-b334-bb0e497467b7','102ee262-53e1-48ed-9756-7c2c84bccb44','DEMO-EXE-02','DEMO-EXE-02','Fundación Puente del Sur (DEMO)',true,false,'Calle de Prueba 117','30999900174','Córdoba','Córdoba',3,'cliente.demo17@example.invalid','CUIT','5000','0000-000-0017',CURRENT_TIMESTAMP),
('22e434d4-c3b9-41cf-93e5-ade8b964c221','102ee262-53e1-48ed-9756-7c2c84bccb44','DEMO-EXE-03','DEMO-EXE-03','Biblioteca Popular Horizonte (DEMO)',true,false,'Calle de Prueba 118','30999900182','Córdoba','Córdoba',3,'cliente.demo18@example.invalid','CUIT','5000','0000-000-0018',CURRENT_TIMESTAMP),
('1abb4a99-de41-43d5-a7e6-b8d99324c066','102ee262-53e1-48ed-9756-7c2c84bccb44','DEMO-EXE-04','DEMO-EXE-04','Cooperadora Escolar Los Lapachos (DEMO)',true,false,'Calle de Prueba 119','30999900190','Córdoba','Córdoba',3,'cliente.demo19@example.invalid','CUIT','5000','0000-000-0019',CURRENT_TIMESTAMP),
('4f863fc2-d7f8-450d-90d2-be77cd963193','102ee262-53e1-48ed-9756-7c2c84bccb44','DEMO-EXE-05','DEMO-EXE-05','Club Social El Encuentro (DEMO)',true,false,'Calle de Prueba 120','30999900204','Córdoba','Córdoba',3,'cliente.demo20@example.invalid','CUIT','5000','0000-000-0020',CURRENT_TIMESTAMP);
DO $guard$ BEGIN
 IF EXISTS(SELECT 1 FROM customers_credit.customers c JOIN rustica_customer_seed s ON c."CompanyId"=s."CompanyId" AND c."NormalizedCode"=s."NormalizedCode" WHERE (to_jsonb(c)-ARRAY['ProfileUpdatedAtUtc']) IS DISTINCT FROM (to_jsonb(s)-ARRAY['ProfileUpdatedAtUtc'])) THEN RAISE EXCEPTION 'Codigo demo ocupado o ficha modificada; no se sobrescribe'; END IF;
 IF EXISTS(SELECT 1 FROM customers_credit.customers c JOIN rustica_customer_seed s ON c."CompanyId"=s."CompanyId" AND c."FiscalDocumentNumber"=s."FiscalDocumentNumber" AND c."NormalizedCode"<>s."NormalizedCode") THEN RAISE EXCEPTION 'Documento demo duplicado'; END IF;
END $guard$;
CREATE TEMP TABLE rustica_customers_before ON COMMIT DROP AS SELECT "Id",to_jsonb(c) snapshot FROM customers_credit.customers c;
INSERT INTO customers_credit.customers SELECT * FROM rustica_customer_seed ON CONFLICT ("CompanyId","NormalizedCode") DO NOTHING;
DO $guard$ BEGIN
 IF EXISTS(SELECT 1 FROM rustica_customers_before b LEFT JOIN customers_credit.customers c ON c."Id"=b."Id" WHERE b.snapshot IS DISTINCT FROM to_jsonb(c)) THEN RAISE EXCEPTION 'Cambió una ficha previa'; END IF;
 IF (SELECT count(*) FROM customers_credit.customers c JOIN rustica_customer_seed s USING("CompanyId","NormalizedCode") WHERE c."IsActive" AND NOT c."CreditEnabled")<>20 THEN RAISE EXCEPTION 'Carga incompleta'; END IF;
END $guard$;
COMMIT;
