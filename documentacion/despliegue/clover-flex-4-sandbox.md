# Clover Flex como terminal de cobro de RI POS

Estado al16/12/2026: comunicación física confirmada y asignación por caja desplegada en feature/ArquitecturaNubeSASS. Los cobros Clover aún no están habilitados en el POS. Main632c5c7 permanece intacta.

## Alcance verificado

El usuario usa Clover como postnet de una caja Windows, con Cloud Pay Display y comercio de prueba La Rústica. La autorización OAuth pertenece al entorno SaaS Torito; no se copiaron tokens OAuth de Windows. AppID M4M8RHAJWQ3H2, MerchantID PBZBS7GECFJS1, RAID HWCMN9R9PCEJG.M4M8RHAJWQ3H2. No son secretos. App Secret/access/refresh token permanecen cifrados y no se muestran en Angular ni Git.

El inventario devolvió un Clover_C406, ID fb025418-3d72-1943-d310-5076ebe79b9c. No se deduce de ese modelo la generación comercial exacta. Usuario confirmó la recepción del mensaje RI POS - Prueba de conexión sin cobro desde Linux. SDK4.1.2 informó connected=true, ready=true, messageSent=true, payments=false; POST/OPTIONS200. Se comprobó el comercio antes del mensaje, sin forceConnect, y se regresó a bienvenida. El contenedor temporal y el token privado de diagnóstico fueron retirados. No hubo transacción financiera.

## Administración por empresa, sucursal y caja

Administración → Pasarelas de cobro → Clover → Configurar cajas Clover. Cada administrador configura sólo las cajas de su empresa. Selecciona una caja activa, el dispositivo consultado a Clover y el RAID de su aplicación. Puede quitar una asignación mientras esta fase no tiene cobros activos.

Para la prueba quedó Torito → Sucursal Centro → Caja1 con el dispositivo físico. Norte permanece sin Clover. La prueba de asignarlo también a Norte devolvió409 DEVICE_ALREADY_ASSIGNED sin cambiar Centro. RAID ajeno400, caja desconocida404 y acceso anónimo401/403 también verificados. La selección visual en Electron queda a revisión del usuario; no se capturaron ventanas por iniciativa del agente.

La tabla payments_cash.clover_register_settings tiene clave empresa/caja, FK compuesta empresa/sucursal/caja, actor y versión concurrente, más unicidad comercio/dispositivo dentro de cada base. Conserva AppID/MerchantID verificados; cambiar la identidad del comercio requiere revisar su asignación. La credencial se obtiene en backend, el inventario se valida antes de guardar y se bloquea la versión de configuración durante el guardado. No se aceptan credenciales ni empresa/sucursal enviadas por el navegador para decidir el contexto.

API con organization.manage:

- GET /api/admin/payment-gateways/clover/registers: cajas de la empresa y asignación, sin secretos; paymentsEnabled=false.
- PUT /api/admin/payment-gateways/clover/registers/{terminalId}: remoteApplicationId/deviceId; comprueba inventario, identidad, permisos, origen y exclusividad.
- DELETE de la misma ruta: quita sólo la asignación de esa empresa. Antes de implementar pagos habrá que impedir quitar/cambiar una asignación con operaciones activas o inciertas.

El aislamiento entre bases/empresas se conserva. No se declara una reserva global de dispositivos entre bases independientes; la siguiente etapa deberá considerar empresas que compartan excepcionalmente el mismo comercio del proveedor.

## Ingreso HTTPS y OAuth

Host https://clover-sandbox.rinformaticos.com.ar en el Nginx existente de10.10.0.7, sin depender del relay Windows. Sólo443 público; DNS-01 reutiliza el helper protegido de SitiosHispanos con scope exclusivo de este host. Emisión, limpieza TXT, renovación simulada y recarga Nginx correctas. Certificado hasta16/03/2027. Timer activo; servicio Result=success/ExecMainStatus=0 después de retirar restricciones incompatibles con Certbot Snap exclusivamente de esa unidad. Otros sitios/certificados sin cambios.

Clover App Settings: Site URL https://clover-sandbox.rinformaticos.com.ar; Alternate Launch Path /tenants/TORITO/clover/launch; respuesta Code. Callback canónico /tenants/TORITO/clover/callback. Usuario completó Clover conectado y API confirmó vinculación. No reutilizar enlaces state de un uso/diez minutos. La autorización de cada empresa debe nacer de su micrositio, nunca de un host recibido en cabeceras.

El API usa Clover:TenantPublicOrigin configurado por operador, HTTPS443 válido sin ruta/query/userinfo. No confía en Host/X-Forwarded-Host. El alias global queda cerrado en SaaS; contexto, state hash, vencimiento, permisos y configuración se validan. Nginx no publica APIs de negocio/admin/POS, no registra querystrings OAuth y valida TLS del backend con su CA y SAN localhost. Ver [procedimiento del ingreso](../../deploy/cloud-dev/nginx/README.md).

## Despliegue y evidencia

Migración aditiva20261216225824_AddCloverRegisterBindings aplicada sólo a carnicerias_saas_dev y la base PILOTO autorizada. No se crearon bases ni se modificó carnicerias_test_visual. Respaldo previo de ambas: backups/clover-bindings-20261216T230309Z, formato custom y TOC verificados; restore no ensayado. Registraciones de esquema actualizadas en directorios local/control. API y aprovisionador se despliegan juntos para que las futuras empresas nazcan con la misma migración.

Pasaron326pruebas C#,388Angular, lint/build web y5de recuperación del despliegue; núcleo diagnóstico5 y adaptador DNS3. Smoke Linux: TORITO/PILOTO ready, micrositios e iconos presentes, API/worker healthy,17contenedores ajenos sin cambios. No se ejecutó la suite de integración que crea otra base. Installer0.3.0 sin reconstruir; las pruebas del portal no implican que un Electron instalado ya incorpore el formulario nuevo.

Incidencias resueltas: herramientas Docker instaladas pero no descubiertas por la CLI; despliegue usa las rutas existentes de Buildx/Compose, verificando propietario/permisos, sin reinstalar Docker. Primera asignación tras refresh devolvió409; el reintento posterior fue correcto. Guard de versión trasladado al SQL bajo bloqueo para evitar discrepancias de precisión temporal .NET/PostgreSQL, igual al patrón OAuth existente. Doble asignación/inventario no habilitan pagos.

## Operación del equipo

Si la bienvenida oculta los controles, tocar una vez cada una de las cuatro esquinas para salir de Cloud Pay Display. Ajustes del dispositivo → Wi-Fi permite recuperar la red; volver a abrir Cloud Pay Display. El usuario ya realizó este circuito con éxito. No restablecer el equipo ni borrar su comercio para resolver este caso.

## Pendiente para cobrar

1. Intención durable antes del envío, referencia externa estable, importes ARS en centavos y estados inciertos recuperables.
2. Servicio persistente de conexión oficial, exclusión por dispositivo y credenciales sólo en servidor; el diagnóstico temporal no es el servicio de cobro.
3. Envío/consulta/cancelación y verificación independiente de comercio, dispositivo, importe, moneda, referencia y resultado, sin acreditar una venta sólo por un evento.
4. Selección exclusiva MP/Clover por ticket, mixto con efectivo/cuenta, confirmación de stock/caja una vez y recuperación tras reinicio.
5. Pruebas físicas de aprobado, rechazado, cancelado, respuesta perdida, reconexión y duplicación. Revisar permisos requeridos por el mecanismo de consulta elegido y parámetros regionales/cuotas/factura antes de habilitarlo.

[Backlog](../../tasks/clover-multi-gateway-todo.md) · [Especificación](../../SPEC-multiple-payment-gateways.md).

## Fuentes verificadas

[Clover Cloud SDK](https://docs.clover.com/dev/docs/cloud-sdk-v3), [instalación/conexión](https://docs.clover.com/dev/docs/configuring-a-cloud-connection), [RAID](https://docs.clover.com/dev/docs/create-your-remote-app-id), [Site URL](https://docs.clover.com/dev/docs/using-cors), [opciones Argentina](https://docs.clover.com/dev/docs/regional-extras), [salir de Cloud Pay Display](https://github.com/clover/codelab-remote-pay-cloud/blob/master/README.md).

Release vigente: release-20261216-08.tar.gz, SHA-256 a5c1893dfb4c841f04e9116113847c303ff6f48237a556c7d16aa5af19f6ee2f, API/Bootstrap a5c1893dfb4c. Release06 fue el primer despliegue de asignación;07 incorporó el guard SQL y08 los estilos del selector. Compilación web conserva avisos previos de tamaño de admin/categories y dependencias CommonJS qrcode/jsbarcode; sin errores de compilación ni lint.
