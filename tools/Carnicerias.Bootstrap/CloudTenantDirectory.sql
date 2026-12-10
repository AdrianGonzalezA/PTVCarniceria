-- Control metadata for the authorized cloud lab. No credentials or business data are stored here.
CREATE SCHEMA IF NOT EXISTS saas_control;
CREATE TABLE IF NOT EXISTS saas_control.tenant_directory (
    "TenantId" uuid PRIMARY KEY CHECK ("TenantId" <> '00000000-0000-0000-0000-000000000000'),
    "CompanyId" uuid NOT NULL UNIQUE CHECK ("CompanyId" <> '00000000-0000-0000-0000-000000000000'),
    "Code" varchar(40) NOT NULL UNIQUE CHECK (length("Code") BETWEEN 2 AND 40 AND "Code" ~ '^[A-Z0-9]([A-Z0-9-]*[A-Z0-9])?$'),
    "DisplayName" varchar(200) NOT NULL CHECK (length(btrim("DisplayName")) > 0 AND "DisplayName" = btrim("DisplayName")),
    "IssuerCuit" varchar(11) NOT NULL UNIQUE CHECK ("IssuerCuit" ~ '^[0-9]{11}$'),
    "ConnectionSecretReference" varchar(80) NOT NULL UNIQUE CHECK ("ConnectionSecretReference" ~ '^[a-z][a-z0-9_-]{0,79}$'),
    "DataProtectionKeyReference" varchar(80) NOT NULL UNIQUE CHECK ("DataProtectionKeyReference" ~ '^[a-z][a-z0-9_-]{0,79}$'),
    "SchemaVersion" varchar(150) NOT NULL CHECK ("SchemaVersion" ~ '^[0-9]{14}_[A-Za-z0-9_]+$'),
    "Status" varchar(16) NOT NULL CHECK ("Status" IN ('ready','unavailable')),
    "Revision" bigint NOT NULL CHECK ("Revision" > 0),
    "CreatedAtUtc" timestamptz NOT NULL,
    "UpdatedAtUtc" timestamptz NOT NULL CHECK ("UpdatedAtUtc" >= "CreatedAtUtc")
);
COMMENT ON TABLE saas_control.tenant_directory IS 'Tenant routing metadata; resources are logical references only; runtime read-only';
