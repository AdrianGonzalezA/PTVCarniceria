#!/usr/bin/env python3
"""Despliega una release compilada de Torito en el laboratorio Linux autorizado."""
import hashlib, json, os, pathlib, platform, secrets, socket, subprocess, sys, tarfile, time, uuid
ROOT = pathlib.Path("/home/usuario/carnicerias-saas-dev")
def require(condition, message):
    if not condition: raise SystemExit(message)
def run(args, **kwargs):
    result = subprocess.run(args, text=True, capture_output=True, **kwargs)
    if result.returncode:
        # No imprimir stdin ni entorno: pueden contener credenciales.
        print(result.stdout[-4000:], file=sys.stderr)
        print(result.stderr[-4000:], file=sys.stderr)
        raise SystemExit("Falló un paso del despliegue; se conservan los recursos y la evidencia.")
    return result.stdout.strip()
require(platform.node() == "RI-VM" and os.getuid() == 1000, "Host/usuario inesperado")
require("10.10.0.7" in run(["hostname", "-I"]).split(), "IP inesperada")
require(ROOT.resolve() == ROOT and (ROOT / ".project").read_text().strip() == "carnicerias-saas-dev", "Directorio inesperado")
require(len(sys.argv) == 4, "Uso: deploy-application.py <archivo.tar.gz> <sha256> <caja-MP-origen>")
archive = pathlib.Path(sys.argv[1]).resolve()
require(archive.parent == ROOT and archive.is_file(), "Paquete fuera del directorio autorizado")
digest = hashlib.sha256(archive.read_bytes()).hexdigest()
require(digest == sys.argv[2], "Huella del paquete distinta")
source_terminal = str(uuid.UUID(sys.argv[3]))
release = ROOT / "releases" / digest[:12]
if not release.exists():
    release.mkdir(parents=True, mode=0o700)
    with tarfile.open(archive) as bundle:
        members = bundle.getmembers()
        require(len(members) < 10000 and sum(m.size for m in members) < 512 * 1024 * 1024, "Paquete demasiado grande")
        for member in members:
            target = (release / member.name).resolve()
            require(target == release or release in target.parents, "Ruta insegura en paquete")
            require(member.isdir() or member.isfile(), "Sólo archivos y directorios regulares")
        bundle.extractall(release, members=members)
    (release / ".artifact").write_text(digest)
else:
    require((release / ".artifact").read_text() == digest, "Release sin marca")
require(not release.is_symlink(), "Release no confiable")
def worker_state():
    result = subprocess.run(["docker", "inspect", "carnicerias-saas-dev-provisioner"], text=True, capture_output=True)
    if result.returncode: return None
    item = json.loads(result.stdout)[0]
    labels = item["Config"].get("Labels") or {}
    require(labels.get("com.docker.compose.project") == "carnicerias-saas-dev" and labels.get("com.docker.compose.service") == "provisioner", "Worker ajeno al proyecto")
    return item
start_provisioner = os.environ.get("CARNICERIAS_LAB_START_PROVISIONER", "true") == "true"
old_worker = worker_state()
previous_worker_running = bool(old_worker and old_worker["State"]["Running"])
if not start_provisioner and previous_worker_running:
    run(["docker", "stop", "--time", "15", "carnicerias-saas-dev-provisioner"], timeout=30)
if not start_provisioner:
    stopped = worker_state()
    require(not stopped or not stopped["State"]["Running"], "El worker normal debe estar detenido en modo de prueba")
seed_image = "carnicerias/saas-bootstrap:" + digest[:12]
api_image = "carnicerias/saas-api:" + digest[:12]
build_cli = ["docker", "build"]
if subprocess.run(["docker", "buildx", "version"], capture_output=True).returncode:
    build_binary = pathlib.Path("/usr/libexec/docker/cli-plugins/docker-buildx")
    require(build_binary.is_file() and build_binary.stat().st_uid == 0 and not (build_binary.stat().st_mode & 0o022), "Buildx instalado no confiable")
    require(subprocess.run([str(build_binary), "version"], capture_output=True).returncode == 0, "Buildx no disponible")
    build_cli = [str(build_binary), "build", "--load"]
for target, image in (("bootstrap", seed_image), ("api", api_image)):
    print("Preparando imagen " + target, flush=True)
    run(build_cli + ["--target", target, "-t", image, str(release)], timeout=300)
private = ROOT / ".secrets"
require(not private.is_symlink(), "Secretos no confiables")
os.chmod(private, 0o700)
def secret(name, default=None):
    path = private / name
    if not path.exists():
        require(default is not None, "Falta secreto requerido: " + name)
        fd = os.open(path, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o400)
        with os.fdopen(fd, "w") as f: f.write(default)
    require(not path.is_symlink(), "Secreto no confiable")
    return path.read_text().strip()
owner_password = secret("owner_password")
secret("owner_connection", "Host=db;Port=5432;Database=carnicerias_saas_dev;Username=carnicerias_saas_owner;Password=" + owner_password)
for name in ("admin_password", "cashier_password", "app_password", "tls_password"):
    secret(name, secrets.token_urlsafe(36))
keys = private / "data-protection"
keys.mkdir(mode=0o700, exist_ok=True)
os.chmod(keys, 0o700)
base_command = ["docker", "run", "--rm", "--user", "1000:1000",
    "--network", "carnicerias-saas-dev-net", "--cpus", "0.5", "--memory", "512m", "--memory-swap", "512m",
    "--pids-limit", "128", "--cap-drop", "ALL", "--security-opt", "no-new-privileges:true",
    "--read-only", "--tmpfs", "/tmp:rw,nosuid,noexec,size=128m,mode=1777",
    "-v", str(release) + ":/release:ro",
    "-e", "CARNICERIAS_CLOUD_OWNER_CONNECTION_FILE=/private/owner_connection"]
if (private / "installation.json").exists():
    print("Verificando Torito sin resembrar configuración ni credenciales", flush=True)
    print(run(base_command + ["-v", str(private) + ":/private:ro", seed_image,
        "show-cloud-tenant", "/private/installation.json"], timeout=60))
else:
    print("Aprovisionando empresa y catálogos", flush=True)
    print(run(base_command + ["-v", str(private) + ":/private",
        "-e", "CARNICERIAS_CLOUD_ADMIN_PASSWORD_FILE=/private/admin_password",
        "-e", "CARNICERIAS_CLOUD_CASHIER_PASSWORD_FILE=/private/cashier_password",
        seed_image, "seed-cloud-lab", "/release/catalog.json", "/private/installation.json"], timeout=180))
installation = json.loads((private / "installation.json").read_text())
target_terminal = installation["terminals"][0]["terminalId"]
require(installation["code"] == "TORITO" and len(installation["terminals"]) == 2, "Instalación inesperada")
print("Importando integraciones cifradas", flush=True)
print(run(base_command + ["-v", str(private) + ":/private:ro", "-v", str(keys) + ":/keys",
    seed_image, "import-cloud-integrations", "/private/integration-transfer-private.pem",
    "/release/integrations.sealed.json", "/private/installation.json", "/keys",
    source_terminal, target_terminal], timeout=120))
print("Registrando directorio verificado", flush=True)
print(run(base_command + ["-v", str(private) + ":/private:ro", seed_image,
    "register-cloud-tenant", "/private/installation.json"], timeout=60))
app_password = secret("app_password")
sql = "\\set app_password '" + app_password + "'\n"
sql += """SELECT format('CREATE ROLE carnicerias_saas_app LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION PASSWORD %L', :'app_password')
WHERE NOT EXISTS (SELECT FROM pg_roles WHERE rolname='carnicerias_saas_app') \\gexec
GRANT CONNECT ON DATABASE carnicerias_saas_dev TO carnicerias_saas_app;
"""
business_schemas = ("platform_access", "catalog_pricing", "inventory", "pos_sales", "payments_cash", "customers_credit", "payment_config")
for schema in business_schemas:
    sql += "GRANT USAGE ON SCHEMA " + schema + " TO carnicerias_saas_app;\n"
    sql += "GRANT SELECT,INSERT,UPDATE,DELETE ON ALL TABLES IN SCHEMA " + schema + " TO carnicerias_saas_app;\n"
    sql += "GRANT USAGE,SELECT,UPDATE ON ALL SEQUENCES IN SCHEMA " + schema + " TO carnicerias_saas_app;\n"
    sql += "ALTER DEFAULT PRIVILEGES FOR ROLE carnicerias_saas_owner IN SCHEMA " + schema + " GRANT SELECT,INSERT,UPDATE,DELETE ON TABLES TO carnicerias_saas_app;\n"
sql += "GRANT USAGE ON SCHEMA saas_control TO carnicerias_saas_app; GRANT SELECT ON TABLE saas_control.tenant_installations, saas_control.tenant_directory TO carnicerias_saas_app;\n"
sql += 'GRANT SELECT ON TABLE public."__EFMigrationsHistory" TO carnicerias_saas_app;\n'
# El directorio ya existe antes de conceder SELECT al runtime.
run(["docker", "exec", "-i", "carnicerias-saas-dev-db", "psql", "-U", "postgres", "-d", "carnicerias_saas_dev", "-q", "-v", "ON_ERROR_STOP=1"], input=sql)
runtime_connection = private / "runtime_connection"
expected_connection = "Host=db;Port=5432;Database=carnicerias_saas_dev;Username=carnicerias_saas_app;Password=" + app_password + ";Maximum Pool Size=20"
if runtime_connection.exists():
    require(runtime_connection.read_text() == expected_connection, "No reemplazar credencial runtime existente")
else: runtime_connection.write_text(expected_connection)
os.chmod(runtime_connection, 0o444)
renew_tls = not (private / "tls.pfx").exists() or subprocess.run(
    ["openssl", "x509", "-checkend", "86400", "-noout", "-in", str(private / "tls.crt")], capture_output=True).returncode != 0
if renew_tls and (private / "tls.pfx").exists():
    require(os.environ.get("CARNICERIAS_LAB_ROTATE_TLS") == "true",
        "Renovación TLS requiere coordinar huellas de ambas cajas y CARNICERIAS_LAB_ROTATE_TLS=true")
if renew_tls:
    renewal = ".tls-renew-" + secrets.token_hex(8)
    run(["openssl", "req", "-x509", "-newkey", "rsa:3072", "-nodes",
        "-keyout", str(private / (renewal + ".key")), "-out", str(private / (renewal + ".crt")),
        "-days", "30", "-subj", "/CN=Carnicerias SaaS laboratorio",
        "-addext", "subjectAltName=IP:10.10.0.7,DNS:localhost",
        "-addext", "extendedKeyUsage=serverAuth"], timeout=30)
    os.chmod(private / (renewal + ".key"), 0o400)
    run(["openssl", "pkcs12", "-export", "-inkey", str(private / (renewal + ".key")),
        "-in", str(private / (renewal + ".crt")), "-out", str(private / (renewal + ".pfx")),
        "-passout", "file:" + str(private / "tls_password")])
    os.replace(private / (renewal + ".key"), private / "tls-key.pem")
    os.replace(private / (renewal + ".crt"), private / "tls.crt")
    os.replace(private / (renewal + ".pfx"), private / "tls.pfx")
os.chmod(private / "tls.pfx", 0o400)
os.chmod(private / "tls.crt", 0o400)
print("Preparando control y aprovisionador SaaS", flush=True)
print(run(["python3", str(ROOT / "prepare-saas-control.py"), seed_image], timeout=180))
config = private / "aspnet"
config.mkdir(mode=0o700, exist_ok=True)
os.chmod(config, 0o700)
config_changed = False
flag_path = config / "CloudTenant__IntegrationsEnabled"
integrations = os.environ.get("CARNICERIAS_LAB_INTEGRATIONS", flag_path.read_text() if flag_path.exists() else "false").strip()
require(integrations in ("true", "false"), "Integraciones debe ser true o false")
# Resource metadata contains references/paths only; preserve other operator-managed entries.
resources_file = private / "tenant_resources"
require(not resources_file.is_symlink(), "Allowlist no confiable")
resources = json.loads(resources_file.read_text()) if resources_file.exists() else []
require(isinstance(resources, list), "Allowlist invalida")
resource_reference = "torito-runtime-connection"
matching = [r for r in resources if r.get("connectionSecretReference") == resource_reference]
require(len(matching) <= 1, "Referencia ambigua")
expected_resource = {"connectionSecretReference": resource_reference,
    "connectionStringFile": "/run/secrets/runtime_connection",
    "dataProtectionKeyReference": "torito-data-protection", "dataProtectionKeysPath": "/keys",
    "integrationsEnabled": integrations == "true"}
if matching:
    require(all(matching[0].get(k) == v for k,v in expected_resource.items() if k != "integrationsEnabled"),
        "No sustituir recursos existentes")
    matching[0]["integrationsEnabled"] = expected_resource["integrationsEnabled"]
else:
    resources.append(expected_resource)
resources_text = json.dumps(resources, indent=2)
resources_changed = not resources_file.exists() or resources_file.read_text() != resources_text
if resources_changed:
    temporary = private / (".tenant-resources-" + secrets.token_hex(8))
    fd = os.open(temporary, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o400)
    with os.fdopen(fd, "w") as f: f.write(resources_text)
    os.replace(temporary, resources_file)
config_changed = config_changed or resources_changed
values = {
    "CloudTenant__TenantId": installation["tenantId"],
    "CloudTenant__CompanyId": installation["companyId"],
    "CloudTenant__Code": "TORITO",
    "CloudTenant__ConnectionStringFile": "/run/secrets/runtime_connection",
    "CloudTenant__DataProtectionKeysPath": "/keys",
    "ARCA_WSAA_CACHE_DIRECTORY": "/keys/wsaa-tickets",
    "CloudTenant__IntegrationsEnabled": integrations,
    "CloudTenant__DirectoryEnabled": "true",
    "CloudTenant__RoutingEnabled": "true",
    "CloudTenant__ResourcesFile": "/run/secrets/tenant_resources",
    "CloudTenant__DynamicResourcesDirectory": "/run/tenant-resources",
    "CloudTenant__DynamicKeysDirectory": "/tenant-keys",
    "OfflineSales__Enabled": "true",
    "OfflineSales__Hours": "8",
    "OfflineSales__MaximumSale": "1000000",
    "SaasOperator__Enabled": "true",
    "SaasOperator__ConnectionStringFile": "/run/secrets/control_api_connection",
    "Kestrel__Certificates__Default__Path": "/run/secrets/tls.pfx",
    "Kestrel__Certificates__Default__Password": secret("tls_password")
}
for name, value in values.items():
    path = config / name
    require(not path.is_symlink(), "Configuración no confiable")
    if path.exists() and path.read_text() == value:
        continue
    temporary = config / ("." + name + "." + secrets.token_hex(8))
    fd = os.open(temporary, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o400)
    with os.fdopen(fd, "w") as f: f.write(value)
    os.replace(temporary, path)
    config_changed = True
previous_application = (ROOT / "application.env").read_text() if (ROOT / "application.env").exists() else None
(ROOT / "application.env").write_text("CARNICERIAS_API_IMAGE=" + api_image + "\nCARNICERIAS_BOOTSTRAP_IMAGE=" + seed_image + "\n")
compose_cli = ["docker", "compose"]
if subprocess.run(compose_cli + ["version"], capture_output=True).returncode:
    compose_binary = pathlib.Path("/usr/libexec/docker/cli-plugins/docker-compose")
    require(compose_binary.is_file() and compose_binary.stat().st_uid == 0 and not (compose_binary.stat().st_mode & 0o022), "Compose instalado no confiable")
    compose_cli = [str(compose_binary)]
    require(subprocess.run(compose_cli + ["version"], capture_output=True).returncode == 0, "Compose no disponible")
compose = compose_cli + ["--project-directory", str(ROOT), "--env-file", str(ROOT / "application.env"),
    "-f", str(ROOT / "compose.yaml"), "-f", str(ROOT / "compose.application.yaml")]
if (ROOT / "compose.clover.yaml").exists():
    require((ROOT / "clover.env").is_file(), "Falta imagen del servicio Clover")
    compose += ["--env-file", str(ROOT / "clover.env"), "-f", str(ROOT / "compose.clover.yaml")]
print("Iniciando API HTTPS", flush=True)
restart = ["--force-recreate"] if renew_tls or config_changed else []
worker_update_started = False
try:
    run(compose + ["config", "--quiet"])
    print(run(compose + ["up", "-d", "--no-deps", "--wait", "--wait-timeout", "150"] + restart + ["api"], timeout=180))
    print(run(["docker", "exec", "carnicerias-saas-dev-api", "curl", "--fail", "--silent",
        "--cacert", "/run/secrets/tls.crt", "https://localhost:8443/tenants/TORITO/api/health/ready"], timeout=30))
    run(["docker", "exec", "carnicerias-saas-dev-api", "curl", "--fail", "--silent", "--output", "/dev/null",
        "--cacert", "/run/secrets/tls.crt", "https://localhost:8443/empresas/TORITO/"], timeout=30)
    if start_provisioner:
        worker_update_started = True
        print(run(compose + ["up", "-d", "--no-deps", "--wait", "--wait-timeout", "150", "provisioner"], timeout=180))
        run(["docker", "exec", "carnicerias-saas-dev-provisioner", "dotnet", "/app/Carnicerias.Bootstrap.dll", "probe-saas-provisioner"], timeout=30)
        # Catch tenants published by the previous worker during the first schema sweep.
        print(run(["python3", str(ROOT / "prepare-saas-control.py"), seed_image], timeout=180))
    else:
        stopped = worker_state()
        require(not stopped or not stopped["State"]["Running"], "Worker activo durante prueba exclusiva")
        print("Aprovisionador detenido para verificación exclusiva de recuperación.", flush=True)
except (SystemExit, subprocess.TimeoutExpired):
    failed_worker = worker_state()
    if worker_update_started and failed_worker and failed_worker["State"]["Running"]:
        run(["docker", "stop", "--time", "15", "carnicerias-saas-dev-provisioner"], timeout=30)
    if previous_application is not None:
        restored = previous_application
        if "CARNICERIAS_BOOTSTRAP_IMAGE=" not in restored:
            restored += "\nCARNICERIAS_BOOTSTRAP_IMAGE=" + seed_image + "\n"
        (ROOT / "application.env").write_text(restored)
        print("Restaurando imagen anterior de la API", flush=True)
        run(compose + ["up", "-d", "--no-deps", "--wait", "--wait-timeout", "150", "--force-recreate", "api"], timeout=180)
        if previous_worker_running and start_provisioner and worker_update_started:
            # Preserve the old image and its health contract, including versions without a probe.
            health = old_worker["Config"].get("Healthcheck")
            has_probe = bool(health and health.get("Test") and health["Test"][0] != "NONE")
            converted = {"test": health["Test"]} if has_probe else {"disable": True}
            if has_probe:
                for source, target in (("Interval", "interval"), ("Timeout", "timeout"), ("StartPeriod", "start_period"), ("StartInterval", "start_interval")):
                    if health.get(source): converted[target] = str(health[source]) + "ns"
                if health.get("Retries"): converted["retries"] = health["Retries"]
            recovery = ROOT / "worker-rollback.compose.json"
            recovery.write_text(json.dumps({"services": {"provisioner": {"image": old_worker["Config"]["Image"], "healthcheck": converted}}}))
            try:
                wait_args = ["--wait", "--wait-timeout", "150"] if has_probe else []
                run(compose + ["-f", str(recovery), "up", "-d", "--no-deps"] + wait_args + ["--force-recreate", "provisioner"], timeout=180)
                if not has_probe:
                    recovered_id = None
                    for attempt in range(6):
                        restored_worker = worker_state()
                        require(restored_worker and restored_worker["State"]["Running"] and restored_worker["RestartCount"] == 0, "Worker anterior sin sonda no permanece en ejecución")
                        if recovered_id is None: recovered_id = restored_worker["Id"]
                        require(restored_worker["Id"] == recovered_id, "Worker reemplazado durante recuperación")
                        if attempt < 5: time.sleep(1)
            finally: recovery.unlink(missing_ok=True)
    raise
print(json.dumps({"tenant":"TORITO", "url":"https://10.10.0.7:18444", "image":api_image, "artifact":digest,
    "branches":[t["branchName"] for t in installation["terminals"]], "terminals":len(installation["terminals"])}))
