#!/bin/bash
# Correct ONLY the RI POS renewal unit to match Certbot Snap execution.
set -euo pipefail
umask 077
[[ $EUID == 0 && "$(hostname -s)" == RI-VM ]] || { echo 'Ejecutar con sudo en RI-VM'; exit 1; }
UNIT=/etc/systemd/system/ri-pos-clover-cert-renew.service
[[ -f "$UNIT" && ! -L "$UNIT" ]] || exit 1
grep -Fxq 'ExecStart=/usr/bin/certbot renew --non-interactive --quiet --cert-name ri-pos-clover --config-dir /var/lib/ri-pos-clover-acme/config --work-dir /var/lib/ri-pos-clover-acme/work --logs-dir /var/lib/ri-pos-clover-acme/logs' "$UNIT" || { echo 'Unidad inesperada: no se modifica'; exit 1; }
BACKUP="/var/backups/ri-pos-clover/renew-service-$(date -u +%Y%m%dT%H%M%SZ)-$$"
install -d -o root -g root -m 700 "$BACKUP"
cp -p -- "$UNIT" "$BACKUP/service"
TMP="$UNIT.ri-pos-$$"
sed '/^NoNewPrivileges=true$/d;/^PrivateTmp=true$/d' "$UNIT" > "$TMP"
chown root:root "$TMP"; chmod 644 "$TMP"; mv -T -- "$TMP" "$UNIT"
/bin/systemctl daemon-reload
/bin/systemctl reset-failed ri-pos-clover-cert-renew.service
if ! /bin/systemctl start ri-pos-clover-cert-renew.service; then
 cp -p -- "$BACKUP/service" "$UNIT"; /bin/systemctl daemon-reload
 echo 'Servicio sigue fallando; unidad anterior restaurada. Revisar sólo sus logs.'; exit 1
fi
/bin/systemctl show ri-pos-clover-cert-renew.service -p Result -p ExecMainStatus -p ExecMainStartTimestamp
/bin/systemctl is-active nginx
