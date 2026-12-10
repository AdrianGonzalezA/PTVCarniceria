#!/usr/bin/env bash
set -euo pipefail
export CARNICERIAS_SAAS_OWNER_PASSWORD
CARNICERIAS_SAAS_OWNER_PASSWORD="$(cat /run/secrets/owner_password)"
psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" <<'SQL'
\getenv owner_password CARNICERIAS_SAAS_OWNER_PASSWORD
CREATE ROLE carnicerias_saas_owner LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION PASSWORD :'owner_password';
ALTER DATABASE carnicerias_saas_dev OWNER TO carnicerias_saas_owner;
REVOKE ALL ON DATABASE carnicerias_saas_dev FROM PUBLIC;
GRANT CONNECT, TEMPORARY ON DATABASE carnicerias_saas_dev TO carnicerias_saas_owner;
ALTER SCHEMA public OWNER TO carnicerias_saas_owner;
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
COMMENT ON DATABASE carnicerias_saas_dev IS 'Laboratorio SaaS aislado; sin datos de la demo';
SQL
unset CARNICERIAS_SAAS_OWNER_PASSWORD
