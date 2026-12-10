-- Operator metadata is isolated from tenant runtime schemas and credentials.
CREATE SCHEMA IF NOT EXISTS saas_operator;
CREATE TABLE IF NOT EXISTS saas_operator.operator_users (
 "Id" uuid PRIMARY KEY, "Username" varchar(100) NOT NULL, "NormalizedUsername" varchar(100) NOT NULL UNIQUE,
 "PasswordHash" varchar(256) NOT NULL, "IsActive" boolean NOT NULL DEFAULT true,
 "CreatedAtUtc" timestamptz NOT NULL);
CREATE TABLE IF NOT EXISTS saas_operator.operator_sessions (
 "Id" uuid PRIMARY KEY, "OperatorId" uuid NOT NULL REFERENCES saas_operator.operator_users("Id"),
 "CredentialHash" char(64) NOT NULL UNIQUE, "CreatedAtUtc" timestamptz NOT NULL,
 "ExpiresAtUtc" timestamptz NOT NULL, "RevokedAtUtc" timestamptz NULL,
 CHECK ("ExpiresAtUtc">"CreatedAtUtc"));
CREATE TABLE IF NOT EXISTS saas_operator.tenant_provisioning_jobs (
 "RequestId" uuid PRIMARY KEY, "TenantId" uuid NOT NULL UNIQUE, "CompanyId" uuid NOT NULL UNIQUE,
 "Code" varchar(40) NOT NULL UNIQUE, "Name" varchar(200) NOT NULL, "IssuerCuit" varchar(11) NOT NULL UNIQUE,
 "AdminUsername" varchar(100) NOT NULL, "AdminEmail" varchar(320) NOT NULL, "AdminPasswordHash" varchar(256) NOT NULL,
 "RequestedBy" uuid NOT NULL REFERENCES saas_operator.operator_users("Id"),
 "Status" varchar(16) NOT NULL CHECK ("Status" IN ('pending','provisioning','ready','failed')),
 "CreatedAtUtc" timestamptz NOT NULL, "UpdatedAtUtc" timestamptz NOT NULL,
 "Attempts" integer NOT NULL DEFAULT 0 CHECK ("Attempts">=0),
 "ErrorCode" varchar(80) NULL, "LastRetriedBy" uuid NULL REFERENCES saas_operator.operator_users("Id"),
 CHECK ("Code" ~ '^[A-Z0-9]([A-Z0-9-]*[A-Z0-9])?$'), CHECK ("IssuerCuit" ~ '^[0-9]{11}$'));
REVOKE ALL ON SCHEMA saas_operator FROM PUBLIC;
REVOKE ALL ON ALL TABLES IN SCHEMA saas_operator FROM PUBLIC;
