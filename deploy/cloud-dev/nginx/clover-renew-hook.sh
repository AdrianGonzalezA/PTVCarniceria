#!/bin/bash
set -euo pipefail
[[ "$(id -u)" == 0 ]] || exit 1
[[ "$RENEWED_LINEAGE" == /var/lib/ri-pos-clover-acme/config/live/ri-pos-clover ]] || exit 1
[[ "$RENEWED_DOMAINS" == clover-sandbox.rinformaticos.com.ar ]] || exit 1
# Initial issue happens before the site is enabled.
[[ -L /etc/nginx/sites-enabled/ri-pos-clover ]] || exit 0
[[ "$(readlink /etc/nginx/sites-enabled/ri-pos-clover)" == /etc/nginx/sites-available/ri-pos-clover ]] || exit 1
/usr/sbin/nginx -t
/bin/systemctl reload nginx
