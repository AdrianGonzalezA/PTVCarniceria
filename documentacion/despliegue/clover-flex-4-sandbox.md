# Clover Flex como terminal de cobro de RI POS

Estado al16/12/2026: circuito de cobro, consulta y conciliación desplegado en feature/ArquitecturaNubeSASS para Torito Centro Caja1. Envío físico de $1.600 confirmado por el usuario, sin presentar tarjeta; recuperación tras reiniciar servicio y cancelación verificadas. La aprobación física con tarjeta sigue pendiente. Main632c5c7 permanece intacta.

## Alcance verificado

El usuario usa Clover como postnet de una caja Windows, con Cloud Pay Display y comercio de prueba La Rústica. La autorización OAuth pertenece al entorno SaaS Torito; no se copiaron tokens OAuth de Windows. AppID M4M8RHAJWQ3H2, MerchantID PBZBS7GECFJS1, RAID HWCMN9R9PCEJG.M4M8RHAJWQ3H2. No son secretos. App Secret/access/refresh token permanecen cifrados y no se muestran en Angular ni Git.

El inventario devolvió un Clover_C406, ID fb025418-3d72-1943-d310-5076ebe79b9c. No se deduce de ese modelo la generación comercial exacta. Usuario confirmó la recepción del mensaje RI POS - Prueba de conexión sin cobro desde Linux. SDK4.1.2 informó connected=true, ready=true, messageSent=true, payments=false; POST/OPTIONS200. Se comprobó el comercio antes del mensaje, sin forceConnect, y se regresó a bienvenida. El contenedor temporal y el token privado de diagnóstico fueron retirados. No hubo transacción financiera.

## Administración por empresa, sucursal y caja

Administración → Pasarelas de cobro → Clover → Configurar cajas Clover. Cada administrador configura sólo las cajas de su empresa. Selecciona una caja activa, el dispositivo consultado a Clover y el RAID de su aplicación. No puede cambiar/quitar una asignación con operaciones activas o inciertas.

Para la prueba quedó Torito → Sucursal Centro → Caja1 con el dispositivo físico. Norte permanece sin Clover. La prueba de asignarlo también a Norte devolvió409 DEVICE_ALREADY_ASSIGNED sin cambiar Centro. RAID ajeno400, caja desconocida404 y acceso anónimo401/403 también verificados. La selección visual en Electron queda a revisión del usuario; no se capturaron ventanas por iniciativa del agente.

La tabla payments_cash.clover_register_settings tiene clave empresa/caja, FK compuesta empresa/sucursal/caja, actor y versión concurrente, más unicidad comercio/dispositivo dentro de cada base. Conserva AppID/MerchantID verificados; cambiar la identidad del comercio requiere revisar su asignación. La credencial se obtiene en backend, el inventario se valida antes de guardar y se bloquea la versión de configuración durante el guardado. No se aceptan credenciales ni empresa/sucursal enviadas por el navegador para decidir el contexto.

API con organization.manage:

- GET /api/admin/payment-gateways/clover/registers: cajas de la empresa y asignación, sin secretos; paymentsEnabled refleja habilitación del servicio SaaS.
- PUT /api/admin/payment-gateways/clover/registers/{terminalId}: remoteApplicationId/deviceId; comprueba inventario, identidad, permisos, origen y exclusividad.
- DELETE de la misma ruta: quita sólo la asignación de esa empresa. El guard de intención activa impide quitar/cambiar una asignación pendiente.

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

## Circuito implementado y aceptación pendiente

El servicio privado persistente deploy/clover-cloud utiliza remote-pay-cloud4.1.2 y ws8.23.3, sin puerto publicado, con clave propia y credenciales sólo en servidor. Reconecta recreando la sesión SDK cuando se pierde ready; no fuerza la conexión ni reinicia una operación de cobro. Verifica comercio AR/ARS antes de enviar. La API publica únicamente operaciones autenticadas por empresa/sucursal/caja/cajero, con permiso y origen comprobados.

payments_cash.clover_payment_intents persiste antes del envío una referencia estable de32 caracteres y referencia externa de12. Consultar, reabrir o reiniciar el servicio consulta esa misma referencia y nunca repite automáticamente el cargo. Un evento de éxito no acredita: se exige consulta independiente con pago online cerrado, moneda ARS, importe exacto, comercio, dispositivo y referencia coincidentes. El NOT_FOUND real del SDK viene con Result=FAIL: se distingue de errores de consulta y no se toma por aprobación. Una ausencia comprobada, dispositivo libre y plazo de seguridad permiten descartar sin cobro; las dudas conservan el bloqueo y la conciliación.

Cobrar venta ofrece Clover sólo para caja asignada con comercio conectado y servicio habilitado. Una operación Clover por ticket, combinable con efectivo/cuenta corriente; selección exclusiva respecto de Mercado Pago. No permite aprobación manual. La confirmación vuelve a consultar, consume la intención una sola vez y confirma stock/caja en la transacción existente. Cancelar sin pago sólo se habilita cuando todos los instrumentos están rechazados; conserva auditoría y libera reservas. No permite descartar cargos aprobados o inciertos.

Firma y posibles duplicados requieren revisión explícita; no se aceptan pagos offline. Propinas, cashback, preautorizaciones, cuotas múltiples y reintegro automático Clover quedan fuera de esta primera entrega. Entrada manual, si la permite el comercio, ocurre exclusivamente en el Flex: RI POS no captura PAN/CVV. CardEntryMethods.ALL sigue la recomendación del SDK Cloud; no implica que Fiserv habilite todos los modos en Argentina.

### Evidencia de esta entrega

- Migración aditiva20261216233348_AddCloverPaymentIntents en las dos bases Linux autorizadas, respaldo custom/TOC backups/clover-payments-20261216T235121Z. Sin nuevas bases, sin restore ensayado y sin modificar base Windows.
- 332 pruebas C#,391 Angular,178 Electron y12 del servicio Clover correctas; lint/build correctos. Permanecen los avisos web previos de SCSS y CommonJS. No se ejecutó integración que crea bases.
- Una solicitud real de $1.600 por Sal Dos Anclas500gr llegó al Flex y el usuario confirmó verla. No se presentó tarjeta. Tras recrear servicio/API se recuperó la misma intención, se canceló y se descartó el ticket. SQL confirmó estado Rejected, sin ProviderPaymentId, sin ConfirmedSaleId y cero ventas para el borrador. Stock disponible restaurado y saldo de caja sin cambios. Se dejó abierta la caja de prueba Centro para el usuario.
- Pendientes con material regional válido: aprobación física, rechazo por tarjeta, mixto, firma, duplicado, pérdida de respuesta después de aprobación, reconexión del dispositivo y validación de comprobantes. Las pruebas unitarias de esos controles no sustituyen su aceptación con el equipo.
- El indicador payments=false del status público de ingreso se refiere al alcance del ingreso OAuth, que no expone APIs de cobro; no es el indicador de disponibilidad interna del POS.

### Tarjetas y aplicación de prueba

Cloud Pay Display ya está instalada. Clover documenta tarjetas de prueba suministradas con Dev Kits y opciones chip/NFC en su guía de Estados Unidos; esos números/resultados no se presumen válidos en Argentina. El usuario confirmó que no recibió tarjetas. Solicitar a Fiserv/Clover Argentina una tarjeta física o datos de ingreso manual de prueba autorizados para este comercio y gateway. No se contactó a terceros por cuenta del usuario. No se encontró documentación oficial de una app que sustituya la tarjeta física en el Flex. No usar una tarjeta bancaria personal: Clover advierte que inserciones EMV reiteradas en equipos de desarrollo pueden bloquearla.

[Tarjetas de prueba, alcance Estados Unidos](https://docs.clover.com/dev/docs/testing-us-payment-flows), [Dev Kits y precaución EMV](https://docs.clover.com/dev/docs/clover-dev-kits), [Clover Argentina desarrolladores](https://ar.clover.com/desarrolladores/), [recuperación y conciliación](https://docs.clover.com/dev/docs/payment-reconciliation-and-recovery), [opciones por operación](https://docs.clover.com/dev/docs/using-per-transaction-settings).

[Backlog](../../tasks/clover-multi-gateway-todo.md) · [Especificación](../../SPEC-multiple-payment-gateways.md).

## Fuentes verificadas

[Clover Cloud SDK](https://docs.clover.com/dev/docs/cloud-sdk-v3), [instalación/conexión](https://docs.clover.com/dev/docs/configuring-a-cloud-connection), [RAID](https://docs.clover.com/dev/docs/create-your-remote-app-id), [Site URL](https://docs.clover.com/dev/docs/using-cors), [opciones Argentina](https://docs.clover.com/dev/docs/regional-extras), [salir de Cloud Pay Display](https://github.com/clover/codelab-remote-pay-cloud/blob/master/README.md).

Release vigente: release-20261216-08.tar.gz, SHA-256 a5c1893dfb4c841f04e9116113847c303ff6f48237a556c7d16aa5af19f6ee2f, API/Bootstrap a5c1893dfb4c. Release06 fue el primer despliegue de asignación;07 incorporó el guard SQL y08 los estilos del selector. Compilación web conserva avisos previos de tamaño de admin/categories y dependencias CommonJS qrcode/jsbarcode; sin errores de compilación ni lint.

Entrega de cobro vigente: release-20261216-12.tar.gz, SHA-256 0e1fe9b880ff36d07ee9127a8103d6945b4876c1fb3e98274e0b7a73783444e2, API/Bootstrap0e1fe9b880ff. El párrafo release08 anterior corresponde al corte histórico de asignación. Instalador0.3.0 sin reconstruir; cliente Electron de la feature compilado y actualizado.

## QR y alcance de cada pasarela

Consulta autenticada de Torito Centro del16/12 devuelve Mercado Pago con qr/qrStatic y Clover con cloud. El QR implementado es Mercado Pago. El QR de Fiserv en el Flex es otra integración: la [guía LATAM oficial](https://docs.clover.com/dev/docs/quick-reference-guides-latam-developers) documenta Pagos QR y su respuesta específica. No se presume cubierto por el circuito actual de tarjeta Clover, ni se probó un pago QR por esta consulta. Integración QR Fiserv pendiente de habilitación regional, análisis de contrato y pruebas propias.

## Corte vigente: QR preparado y recuperación de ticket (16/12, noche)

Entrega14 API/Bootstrap241a2cec4bdb, artefacto241a2cec4bdb8a8818011db301c65d38df633a7e33776695d18f6b9c2ada85b1. Servicio Clover119647b3b304. Se corrigió el bloqueo de ticket rechazado: POST reopen-unpaid comprueba que no exista dinero aprobado, cargo en proceso o resultado incierto, devuelve el plan a Prepared y conserva los instrumentos rechazados y la intención para auditoría. Preparar de nuevo sólo elimina instrumentos no enviados; no borra el historial vinculado. La UI permite conservar borrador, cancelar venta y elegir nuevamente en las opciones superiores. Quitado combo de reemplazo; los rechazos históricos no desbloquean operaciones nuevas activas.

El borrador real del usuario, ticketA por $21.509, tenía un único Clover Rejected y cero acreditado. Se recuperó a Prepared por API, sin cambiar el objeto del borrador ni sus productos; se mantuvo un intento rechazado. No se borró ni se confirmó la venta. Cancelación recibida desde la terminal se comunica como Pago cancelado en Clover sólo después de consultar ausencia y estado libre; un evento aislado no acredita ni libera un pago dudoso. Se vuelve a bienvenida al finalizar cuando el SDK confirma estado libre. QR incierto tras reinicio no se libera por el plazo de ausencia usado para tarjeta.

333C#,391Angular y19pruebas Node correctas; tras guard final de historial97de POS correctas nuevamente. Lint/build sin errores y con avisos web previos. Migración20261217003940_AddCloverQrMode agrega una sola columna PaymentMode con default card; aplicada únicamente a las dos bases Linux autorizadas. Respaldo custom/TOC clover-qr-20261217T004133Z; restore no ensayado. Instalador no reconstruido; cliente Electron de feature actualizado. Sin cambios main ni WindowsDB.

### Contrato QR oficial y bloqueo externo

Consultados los documentos vinculados desde la [guía oficial LATAM](https://docs.clover.com/dev/docs/quick-reference-guides-latam-developers): [Custom Tender v1.3,03/11/2026](https://clover.box.com/s/wgv2dq9ic19jv9sfw3o2g21iokowekib) y [Pagos QR3.1 respuesta v1.0,26/03/2026](https://clover.box.com/s/ilwjfjajmxye4sk2zwojdwhgd725ncds). La primera guía indica migrar al tender QR API, no implementar nuevo desarrollo sobre QR Posnet obsoleto. La habilitación QR API reemplaza al anterior y no se revierte; no se activó ni modificó esa opción.

El SDK Cloud4.1.2 no contiene setters CustomTender. El adaptador QR usa el [REST Cloud oficial](https://docs.clover.com/dev/docs/build-a-cloud-connection-request) con OAuth de servidor, TLS verificado, host fijo, número de serie obtenido del inventario autorizado, X-POS-Id e Idempotency-Key estables, sin reintento de POST. Envía final=true, importe exacto, externalPaymentId, customTender ar.com.fiserv.fiservqr.dev.api y customTenderRequired=true: nunca cae a tarjeta si falta QR. Antes del envío comprueba tender habilitado y dispositivo. La respuesta QR admite moneda ars y estructura de tender/QR_CODE documentada; no exige campos State/Type de tarjeta ausentes en QR, pero sí coincidencia de importe, dispositivo, referencia, online y resultado en consulta independiente. HTTP200 no acredita;209 se considera cancelación pendiente de comprobación. No procesa BIN, PAN ni datos de billetera en el cliente.

El usuario no encuentra Pagos QR ni en el equipo ni en App Market. Consulta autenticada al proveedor confirmó fiservTenders=[]; el dispositivo asignado tiene serial disponible. Una prueba inicial de ping REST con UUID devolvió400 porque el encabezado requiere serial, corregido en el diseño del adaptador. Sin pagos enviados por REST. Clover:QrEnabled permanece false por defecto; API rechaza inicios QR y UI lo indica como pendiente de habilitación. Para continuar, Fiserv/Clover debe habilitar Pagos QR3.3.2-dev/QR API para el comercio sandbox PBZBS7GECFJS1 y su Flex. No se contactó al proveedor ni se modificaron permisos o configuración del comercio. La prueba física QR/aprobación/cancelación queda bloqueada por esa disponibilidad; tests con dobles no prueban la interoperabilidad real SDK/REST del equipo.

### Cobros desde Ventas del Clover y contingencia

MODO es una billetera que puede pagar el QR Fiserv; no sustituye la habilitación del receptor. Un pago iniciado desde Ventas del propio Flex no lleva la referencia de RI POS y hoy no se vincula automáticamente. Puede asentarse como medio externo manual con sus datos de comprobante, sin reenviar otro cargo; el cobro no se importa ni valida automáticamente como Clover integrado. Pendiente: asociación verificada por identificador proveedor, unicidad para impedir aplicarlo dos veces, conciliación y resolución de diferencias. Nunca asociar sólo por importe.

Ante caída de Internet del local, el Flex puede tener conectividad propia por SIM, si está contratada/habilitada. Ante falta total de red, el [soporte Argentina](https://docs.clover.com/dev/docs/argentine-merchants) admite offline sujeto a configuración/aceptación del comercio. No equivale a autorización inmediata: puede rechazarse al reconectar. Pendiente en RI POS un estado externo pendiente de autorización, límites autorizados por el comercio, seguimiento/rechazo/conciliación; la integración actual sigue online-only y no acepta silenciosamente offline. El lugar de habilitación corresponde a la configuración del comercio/dispositivo Clover; no se confirmó un recorrido exacto para la versión argentina del usuario ni se cambió su configuración. [Conectividad Flex Argentina](https://ar.clover.com/ayuda/), [tratamiento de offline](https://docs.clover.com/dev/docs/handling-offline-payments).

16/12, ajuste solicitado de pantalla: retirados los botones adicionales Conservar borrador y volver a la venta y Descartar venta sin pagos recibidos, junto con el controlador sin uso de descarte. Se conservan Volver a la venta y Cancelar venta habituales; la recuperación segura del plan sin cobro permanece en el guardado/cancelación existentes. Build web correcto y Electron actualizado; sin cambios funcionales de cobro ni pruebas nuevas para esta retirada visual reversible. Entrega15, API/Bootstrap84494b651070, SHA-25684494b6510700d4618976ad012b1431e0cd6355773e5ef19d7def5e830e0e81e. Main sin cambios.
