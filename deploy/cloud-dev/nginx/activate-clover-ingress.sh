#!/bin/bash
# Run interactively with sudo on RI-VM. Only adds the RI POS Clover host.
set -euo pipefail
umask 077
[[ $EUID == 0 && "$(hostname -s)" == RI-VM ]] || { echo 'Ejecutar con sudo en RI-VM'; exit 1; }
ROOT=/home/usuario/carnicerias-saas-dev
[[ "$(cat "$ROOT/.project")" == carnicerias-saas-dev ]] || exit 1
SOURCE="$(cd -- "$(dirname -- "$0")" && pwd -P)"
[[ "$SOURCE" == "$ROOT/nginx-candidate" ]] || { echo 'Directorio de preparación inesperado'; exit 1; }
DOMAIN=clover-sandbox.rinformaticos.com.ar
ACME=/var/lib/ri-pos-clover-acme
SITE=/etc/nginx/sites-available/ri-pos-clover
ENABLED=/etc/nginx/sites-enabled/ri-pos-clover
CA=/etc/nginx/ri-pos-clover-upstream-ca.crt
HOOK=/usr/local/libexec/ri-pos-clover-dns.py
RENEW=/usr/local/libexec/ri-pos-clover-renew.sh
for item in "$SOURCE/clover-dns-hook.py" "$SOURCE/clover-renew-hook.sh" "$SOURCE/clover-sandbox-https.conf" "$ROOT/.secrets/tls.crt"; do
 [[ -f "$item" && ! -L "$item" ]] || { echo 'Falta archivo de preparación confiable'; exit 1; }
done
[[ -x /usr/local/sbin/ri-cpanel-dns ]] || { echo 'Falta el helper DNS protegido existente'; exit 1; }
[[ ! -L "$SITE" && ! -L "$CA" ]] || { echo 'Destino inesperado'; exit 1; }
if [[ -e "$SITE" ]]; then grep -Fxq '# RI POS Clover public ingress. Separate from other Nginx sites.' "$SITE" || { echo 'El sitio existente no pertenece a esta preparación'; exit 1; }; fi
if [[ -e "$ENABLED" || -L "$ENABLED" ]]; then [[ -L "$ENABLED" && "$(readlink "$ENABLED")" == "$SITE" ]] || { echo 'Enlace de sitio inesperado'; exit 1; }; fi
/usr/sbin/nginx -t
/bin/systemctl is-active --quiet nginx
install -d -o root -g root -m 700 "$ACME" "$ACME/config" "$ACME/work" "$ACME/logs"
mkdir -p /usr/local/libexec
install -o root -g root -m 700 "$SOURCE/clover-dns-hook.py" "$HOOK"
install -o root -g root -m 700 "$SOURCE/clover-renew-hook.sh" "$RENEW"
/usr/bin/python3 -c 'import ast,sys; ast.parse(open(sys.argv[1]).read())' "$HOOK"
if [[ ! -s "$ACME/config/live/ri-pos-clover/fullchain.pem" ]]; then
 echo 'Se solicitará HTTPS por DNS. Certbot puede pedir correo y aceptación de sus condiciones.'
 /usr/bin/certbot certonly --manual --preferred-challenges dns \
  --manual-auth-hook "/usr/bin/python3 $HOOK auth" --manual-cleanup-hook "/usr/bin/python3 $HOOK cleanup" \
  --deploy-hook "$RENEW" --config-dir "$ACME/config" --work-dir "$ACME/work" --logs-dir "$ACME/logs" \
  --cert-name ri-pos-clover -d "$DOMAIN"
fi
LIVE="$ACME/config/live/ri-pos-clover"
/usr/bin/openssl verify -purpose sslserver -verify_hostname "$DOMAIN" -CAfile /etc/ssl/certs/ca-certificates.crt -untrusted "$LIVE/fullchain.pem" "$LIVE/cert.pem"
/usr/bin/openssl x509 -in "$LIVE/cert.pem" -noout -checkend 86400
BACKUP="/var/backups/ri-pos-clover/$(date -u +%Y%m%dT%H%M%SZ)-$$"
install -d -o root -g root -m 700 "$BACKUP"
[[ ! -e "$SITE" ]] || cp -p -- "$SITE" "$BACKUP/site.conf"
[[ ! -e "$CA" ]] || cp -p -- "$CA" "$BACKUP/upstream-ca.crt"
HAD_LINK=false; [[ ! -L "$ENABLED" ]] || HAD_LINK=true
restore() {
 if [[ -f "$BACKUP/site.conf" ]]; then cp -p -- "$BACKUP/site.conf" "$SITE"; else rm -f -- "$SITE"; fi
 if [[ -f "$BACKUP/upstream-ca.crt" ]]; then cp -p -- "$BACKUP/upstream-ca.crt" "$CA"; else rm -f -- "$CA"; fi
 if [[ "$HAD_LINK" == false && -L "$ENABLED" && "$(readlink "$ENABLED")" == "$SITE" ]]; then rm -- "$ENABLED"; fi
}
install -o root -g root -m 644 "$SOURCE/clover-sandbox-https.conf" "$SITE"
install -o root -g root -m 644 "$ROOT/.secrets/tls.crt" "$CA"
[[ -L "$ENABLED" ]] || ln -s -- "$SITE" "$ENABLED"
if ! /usr/sbin/nginx -t; then restore; echo 'Validación fallida: sólo archivos propios restaurados, Nginx no recargado'; exit 1; fi
if ! /bin/systemctl reload nginx; then restore; /usr/sbin/nginx -t && /bin/systemctl reload nginx; echo 'Recarga fallida: restaurada configuración anterior'; exit 1; fi
cat > /etc/systemd/system/ri-pos-clover-cert-renew.service <<'UNIT'
[Unit]
Description=Renew only the RI POS Clover HTTPS certificate
After=network-online.target nginx.service
Wants=network-online.target
[Service]
Type=oneshot
TimeoutStartSec=30min
# Certbot Snap uses its own execution environment.
ExecStart=/usr/bin/certbot renew --non-interactive --quiet --cert-name ri-pos-clover --config-dir /var/lib/ri-pos-clover-acme/config --work-dir /var/lib/ri-pos-clover-acme/work --logs-dir /var/lib/ri-pos-clover-acme/logs
UNIT
cat > /etc/systemd/system/ri-pos-clover-cert-renew.timer <<'UNIT'
[Unit]
Description=Schedule RI POS Clover certificate renewal
[Timer]
OnCalendar=*-*-* 03,15:17:00
RandomizedDelaySec=1h
Persistent=true
[Install]
WantedBy=timers.target
UNIT
chmod 644 /etc/systemd/system/ri-pos-clover-cert-renew.service /etc/systemd/system/ri-pos-clover-cert-renew.timer
/bin/systemctl daemon-reload
/bin/systemctl enable --now ri-pos-clover-cert-renew.timer
/usr/bin/curl --fail --silent --show-error --resolve "$DOMAIN:443:127.0.0.1" "https://$DOMAIN/clover/status"
echo '
Host Clover instalado en el Nginx existente; falta comprobar acceso externo y configurar origen SaaS y Site URL en Clover.'
