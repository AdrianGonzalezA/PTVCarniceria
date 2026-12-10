#!/usr/bin/env python3
"""Provisiona SOLO el laboratorio autorizado en RI-VM; no modifica otros proyectos."""
import json, os, pathlib, platform, secrets, socket, subprocess
ROOT = pathlib.Path("/home/usuario/carnicerias-saas-dev")
PROJECT = "carnicerias-saas-dev"
def run(args):
    return subprocess.run(args, check=True, text=True, capture_output=True).stdout.strip()
def require(condition, message):
    if not condition:
        raise SystemExit(message)
require(platform.node() == "RI-VM", "Host inesperado")
require("10.10.0.7" in run(["hostname", "-I"]).split(), "IP del host inesperada")
require(pathlib.Path(__file__).resolve().parent == ROOT, "Directorio inesperado")
require(not ROOT.is_symlink() and ROOT.stat().st_uid == os.getuid(), "Directorio no confiable")
marker = ROOT / ".project"
resources = [("container", "carnicerias-saas-dev-db"), ("volume", "carnicerias-saas-dev-pgdata"), ("network", "carnicerias-saas-dev-net")]
has_data = False
for kind, name in resources:
    result = subprocess.run(["docker", kind, "inspect", name], text=True, capture_output=True)
    if result.returncode == 0:
        require(marker.exists() and marker.read_text().strip() == PROJECT, "Recurso existente sin marca de propiedad")
        has_data = has_data or kind == "volume"
        data = json.loads(result.stdout)[0]
        labels = data.get("Config", {}).get("Labels", {}) if kind == "container" else data.get("Labels", {})
        require(labels.get("com.docker.compose.project") == PROJECT, "Recurso de otro proyecto")
    else:
        require(any(x in result.stderr.lower() for x in ("no such", "not found")), "No se pudo inventariar el recurso")
if marker.exists():
    require(marker.read_text().strip() == PROJECT, "Marca inesperada")
else:
    require(not (ROOT / ".secrets").exists(), "Secretos existentes sin marca")
    with socket.socket() as probe:
        probe.bind(("127.0.0.1", 55434))
    marker.write_text(PROJECT + "\n")
os.chmod(ROOT, 0o700)
secret_dir = ROOT / ".secrets"
secret_dir.mkdir(mode=0o700, exist_ok=True)
require(not secret_dir.is_symlink(), "Directorio de secretos no confiable")
os.chmod(secret_dir, 0o700)
for name in ("postgres_password", "owner_password"):
    path = secret_dir / name
    require(not has_data or path.exists(), "Falta un secreto de una base existente; recuperar, no regenerar")
    if not path.exists():
        fd = os.open(path, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o400)
        with os.fdopen(fd, "w") as f:
            f.write(secrets.token_urlsafe(48))
    require(not path.is_symlink() and path.stat().st_uid == os.getuid(), "Archivo de secreto no confiable")
    # El padre 0700 protege al host; postgres del contenedor necesita lectura del bind mount.
    os.chmod(path, 0o444)
os.chdir(ROOT)
run(["docker", "compose", "config", "--quiet"])
run(["docker", "compose", "up", "-d", "--wait", "--wait-timeout", "150", "db"])
print(run(["docker", "compose", "ps", "--format", "json"]))
