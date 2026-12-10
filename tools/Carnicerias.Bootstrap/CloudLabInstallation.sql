CREATE SCHEMA IF NOT EXISTS saas_control;
CREATE TABLE IF NOT EXISTS saas_control.tenant_installations (
    "TenantId" uuid PRIMARY KEY,
    "CompanyId" uuid NOT NULL UNIQUE REFERENCES platform_access.companies ("Id"),
    "Code" varchar(40) NOT NULL UNIQUE,
    "CreatedAtUtc" timestamptz NOT NULL,
    "IntegrationTransferHash" varchar(64)
);
