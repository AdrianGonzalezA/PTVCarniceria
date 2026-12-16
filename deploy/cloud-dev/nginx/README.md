# Ingreso Clover en el Nginx existente de RI-VM

## Estado vigente — 16/12/2026, ingreso Linux y OAuth confirmados

El host https://clover-sandbox.rinformaticos.com.ar está activo en el Nginx existente del Linux. Certificado válido hasta16/03/2027; emisión DNS-01 y renovación simulada con recarga verificadas. Servicio programado corregido para Certbot Snap retirando PrivateTmp/NoNewPrivileges exclusivamente de esta unidad: Result=success, ExecMainStatus=0; timer activo. No se modificaron sitios ni certificados ajenos. El operador ejecutó las acciones sudo; SSH usuario funciona, root con la llave existente fue rechazado por el servidor.

Origen canónico SaaS cambiado al nuevo dominio y reiniciada sólo la API existente, conservando identidad del contenedor; TORITO/PILOTO ready. Sondeo externo TLS válido: status200, callback inválido400, APIs/tenant inexistente404. Linux no alcanza su propio ingreso WAN: comprobación local con SNI y --resolve, sin desactivar TLS. Primer intento con Compose no reconocido no sustituyó la API; se restauró origen y se aplicó después mediante reinicio controlado.

Usuario completó OAuth y reportó Clover conectado; API confirmó vinculación e inventario de un dispositivo Clover_C406. No equivale todavía a aceptación de pagos. Cloud Pay Display iniciado; usuario recuperó Wi-Fi saliendo por las cuatro esquinas y autorizó continuar. Preparado diagnóstico SDK4.1.2 aislado, sin cambios en dependencias POS/main: sólo conexión, comprobación de comercio, mensaje y regreso a bienvenida, sin cobros. Cinco pruebas del núcleo aprobadas. Prueba física de mensaje confirmada por usuario; cobro durable/conciliación siguen en backlog. Alternate Launch Path esperado: /tenants/TORITO/clover/launch.

Las secciones siguientes conservan la secuencia histórica: sus estados pendientes anteriores quedan sustituidos por este estado vigente. No versionar enlaces OAuth de un uso, tokens ni secretos.

Host: clover-sandbox.rinformaticos.com.ar. Sólo443 público; validación HTTPS por DNS-01 mediante el helper cPanel/SitiosHispanos ya instalado. DNS A observado186.123.165.118. No se necesita el túnel de Windows para este ingreso una vez activado.

## Preparación histórica

Preparación y pruebas sin privilegios completadas el16/12/2026. No se activó el Nginx real desde el agente: sudo exige contraseña en la sesión del operador. Archivos preparados en /home/usuario/carnicerias-saas-dev/nginx-candidate. API/Bootstrap mantienen f470414e9b58; esta preparación no aplica migraciones, no modifica bases ni habilita pagos Clover.

## Activar

En una terminal de RI-VM ejecutar:

~~~bash
sudo bash /home/usuario/carnicerias-saas-dev/nginx-candidate/activate-clover-ingress.sh
~~~

Ingresar sudo sólo en esa terminal. El asistente de Certbot puede pedir correo y aceptación de sus condiciones; no las acepta por adelantado. La validación DNS puede tardar varios minutos. Si falla antes de publicar el sitio, no se recarga Nginx. Conservar la salida sin compartir archivos de credenciales.

El script comprueba host/proyecto y Nginx actual; instala dos hooks root propios; solicita certificado con directorios exclusivos /var/lib/ri-pos-clover-acme; valida cadena pública, nombre y vigencia; respalda sólo sus archivos anteriores en /var/backups/ri-pos-clover; instala /etc/nginx/sites-available/ri-pos-clover y su enlace; ejecuta nginx -t y recarga el mismo servicio. Ante fallo de configuración/recarga restaura sólo sus archivos. No reinicia Docker ni otros proyectos. Crea timer/servicio ri-pos-clover-cert-renew con su propio config-dir/cert-name: no modifica los temporizadores o certificados ajenos. Si el paso final del timer falla, puede quedar el host ya activo; revisar y repetir, sin borrar certificados.

La renovación reutiliza el helper protegido /usr/local/sbin/ri-cpanel-dns, sus credenciales y su bloqueo compartido. El adaptador sólo cambia DOMAIN/NAME para _acme-challenge.clover-sandbox.rinformaticos.com.ar.; no copia tokens ni amplía el acceso de la aplicación. Rechaza cualquier otro dominio, acción o cambio de interfaz del helper. Su código final queda root en /usr/local/libexec/ri-pos-clover-dns.py. El deploy hook sólo recarga para el lineage y dominio de Clover, después de nginx -t.

## Comprobar antes de cambiar Clover

~~~bash
python deploy/cloud-dev/nginx/verify-public-ingress.py
~~~

Ejecutar el sondeo público desde Windows u otro equipo externo: el Linux no tiene retorno a su propia IP WAN. Para comprobación local usar curl --resolve clover-sandbox.rinformaticos.com.ar:443:127.0.0.1, manteniendo TLS verificado.

Comprobar también el timer y ensayar renovación real de staging con privilegios:

~~~bash
sudo systemctl status ri-pos-clover-cert-renew.timer
sudo certbot renew --dry-run --run-deploy-hooks --cert-name ri-pos-clover --config-dir /var/lib/ri-pos-clover-acme/config --work-dir /var/lib/ri-pos-clover-acme/work --logs-dir /var/lib/ri-pos-clover-acme/logs
~~~

La emisión inicial, API DNS real, propagación, renovación y activación requieren esa ejecución del operador; no se declaran verificadas con las pruebas sintácticas. El dry-run no reemplaza el certificado válido por uno de staging.

Después del acceso externo verificado: cambiar Clover:TenantPublicOrigin del SaaS al nuevo origen y recargar únicamente la API por el procedimiento Docker existente. En la app sandbox Clover: Site URL https://clover-sandbox.rinformaticos.com.ar (sin ruta adicional), Alternate Launch Path /tenants/TORITO/clover/launch, respuesta OAuth Code. El redirect canónico será https://clover-sandbox.rinformaticos.com.ar/tenants/TORITO/clover/callback. Ajustar sólo los campos necesarios; no enviar secretos al navegador ni registrar un host distinto. Generar enlace OAuth nuevo. Retirar el relay Windows después de comprobar la vinculación y el nuevo ingreso; no cortar un flujo a medio camino.

## Límites y pruebas realizadas

Se publica página de estado y rutas GET canónicas Clover por tenant, con resolución/aislamiento/validación de state en la API. No se publican APIs de negocio, administración, Superadmin ni POS remoto. Sin cookies/cabeceras de autorización entrantes hacia el callback ni reintento automático upstream. Nginx valida certificado backend usando CA propia y SAN localhost; no se desactiva TLS. El acceso no registra querystrings code/state.

nginx1.18 real, instancia temporal únicamente127.0.0.1:18445 con certificado de prueba propio confiado explícitamente por el cliente de prueba, detenida al concluir. Sintaxis válida; status200, callback falso400, APIs404, POST405, rutas no canónicas404; CA upstream incorrecta502 y query no registrada. Guard de instalación sin root rechazado. Tres pruebas unitarias del scope DNS y sintaxis Python/Bash correctas. No se llamó API cPanel ni CA para emitir durante estas pruebas; el Nginx en servicio permaneció sin cambios del agente.

Al rotar el certificado privado del API SaaS hay que actualizar /etc/nginx/ri-pos-clover-upstream-ca.crt y validar/recargar Nginx. No solucionar fallos con proxy_ssl_verify off. La renovación pública no reemplaza ese certificado backend.

Fuentes: [Clover Site URL/redirect/launch](https://docs.clover.com/dev/docs/using-cors), [Nginx proxy TLS](https://nginx.org/en/docs/http/ngx_http_proxy_module.html#proxy_ssl_verify), [Certbot](https://eff-certbot.readthedocs.io/en/stable/using.html). Patrón reutilizado de /home/usuario/ridocflow-beta/current/tools/deploy/cpanel_dns_hook.py y helper RI-Certbot-cPanel existente; esos archivos no fueron editados.

### Prueba física completada — 16/12/2026

Diagnóstico ejecutado desde Linux con SDK oficial4.1.2: status=ready, connected=true, ready=true, messageSent=true, payments=false; POST y OPTIONS oficiales devolvieron200. Usuario confirmó se recibió. Se envió únicamente RI POS - Prueba de conexión sin cobro y se volvió a bienvenida; no venta, autorización, cancelación ni devolución financiera. Comercio de onDeviceReady contrastado antes del mensaje y conexión sin forceConnect. Contenedor temporal rootless/read-only eliminado al terminar. Token temporal privado eliminado del servidor y archivos auxiliares retirados del API; no exportado a Windows/Angular ni versionado. El API sigue con sus credenciales cifradas.

La copia inicial al tmpfs del API con docker cp no fue admitida; se utilizó entrada estándar dentro del contenedor, conservando readonly/noexec y sin reiniciar ni modificar el servicio. Primer helper .NET ajustado para validación específica y ejecución sólo Linux antes de publicar.

Asignación por caja desplegada en SaaS. Pendiente: intención durable, envío/consulta/cancelación/verificación financiera y UI POS. La comunicación física aprobada no habilita todavía Clover como medio integrado.
