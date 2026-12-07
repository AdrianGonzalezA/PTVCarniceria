-- Habilitación de laboratorio solo para el rol de caja de La Rústica.
DO $guard$ BEGIN IF current_database()<>'carnicerias_test_visual' THEN RAISE EXCEPTION 'Base no autorizada'; END IF; END $guard$;
INSERT INTO platform_access.company_role_permission_overrides ("CompanyId","RoleId","PermissionId","IsGranted","UpdatedByUserId","UpdatedAtUtc")
SELECT c."Id",r."Id",p."Id",true,u."Id",CURRENT_TIMESTAMP
FROM platform_access.companies c CROSS JOIN platform_access.roles r CROSS JOIN platform_access.permissions p CROSS JOIN platform_access.users u
WHERE c."Id"='102ee262-53e1-48ed-9756-7c2c84bccb44' AND r."Id"='e785d672-12c8-42b7-a862-69613dcf1268' AND p."Code"='pos.sales.return'
AND u."Id"='2002fa6e-060f-4341-89da-c850dbcbc547'
ON CONFLICT ("CompanyId","RoleId","PermissionId") DO NOTHING;
