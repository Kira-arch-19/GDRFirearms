#!/bin/bash
(
set -euo pipefail
# Eseguito da postgres soltanto su un nuovo cluster. Non usare per cambiare credenziali esistenti.
app_pw=$(cat /run/gdr-db-secrets/app-password)
mig_pw=$(cat /run/gdr-db-secrets/migration-password)
psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" -v app_pw="$app_pw" -v mig_pw="$mig_pw" <<'SQL'
CREATE ROLE gdr_migrator LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE PASSWORD :'mig_pw';
CREATE ROLE gdr_app LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE PASSWORD :'app_pw';
REVOKE ALL ON DATABASE gdrfirearms FROM PUBLIC;
ALTER DATABASE gdrfirearms OWNER TO gdr_migrator;
GRANT CONNECT ON DATABASE gdrfirearms TO gdr_app;
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
ALTER SCHEMA public OWNER TO gdr_migrator;
GRANT USAGE ON SCHEMA public TO gdr_app;
ALTER DEFAULT PRIVILEGES FOR ROLE gdr_migrator IN SCHEMA public GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO gdr_app;
ALTER DEFAULT PRIVILEGES FOR ROLE gdr_migrator IN SCHEMA public GRANT USAGE, SELECT ON SEQUENCES TO gdr_app;
SQL
unset app_pw mig_pw

)
