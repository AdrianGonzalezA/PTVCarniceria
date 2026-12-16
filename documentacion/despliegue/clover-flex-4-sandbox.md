# Clover Flex 4 — puesta en marcha sandbox

## Estado vigente — 16/12/2026, ingreso Linux y OAuth confirmados

El host https://clover-sandbox.rinformaticos.com.ar está activo en el Nginx existente del Linux. Certificado válido hasta16/03/2027; emisión DNS-01 y renovación simulada con recarga verificadas. Servicio programado corregido para Certbot Snap retirando PrivateTmp/NoNewPrivileges exclusivamente de esta unidad: Result=success, ExecMainStatus=0; timer activo. No se modificaron sitios ni certificados ajenos. El operador ejecutó las acciones sudo; SSH usuario funciona, root con la llave existente fue rechazado por el servidor.

Origen canónico SaaS cambiado al nuevo dominio y reiniciada sólo la API existente, conservando identidad del contenedor; TORITO/PILOTO ready. Sondeo externo TLS válido: status200, callback inválido400, APIs/tenant inexistente404. Linux no alcanza su propio ingreso WAN: comprobación local con SNI y --resolve, sin desactivar TLS. Primer intento con Compose no reconocido no sustituyó la API; se restauró origen y se aplicó después mediante reinicio controlado.

Usuario completó OAuth y reportó Clover conectado; API confirmó vinculación e inventario de un dispositivo Clover_C406. No equivale todavía a aceptación de pagos. Cloud Pay Display iniciado; usuario recuperó Wi-Fi saliendo por las cuatro esquinas y autorizó continuar. Preparado diagnóstico SDK4.1.2 aislado, sin cambios en dependencias POS/main: sólo conexión, comprobación de comercio, mensaje y regreso a bienvenida, sin cobros. Cinco pruebas del núcleo aprobadas. La prueba física sigue pendiente de resultado; cobro durable/conciliación siguen en backlog. Alternate Launch Path esperado: /tenants/TORITO/clover/launch.

Las secciones siguientes conservan la secuencia histórica: sus estados pendientes anteriores quedan sustituidos por este estado vigente. No versionar enlaces OAuth de un uso, tokens ni secretos.

16/12/2026. Trabajo en feature/ArquitecturaNubeSASS. Usuario dispone del Flex4, modo desarrollador y asociación sandbox. Alcance confirmado: **terminal de cobro de una caja Windows**; ejecutar RI POS completo en Android queda para otra etapa.

## Estado comprobado

Código existente: configuración OAuth sandbox por empresa, renovación protegida, consulta de comercio y listado de dispositivos. No hay intención de pago Clover, asignación por caja ni confirmación integrada de venta. El endpoint de disponibilidad sólo ofrece Mercado Pago. En SaaS CloudTenantRoutingMiddleware rechaza rutas Clover porque el callback actual es global y no identifica tenants con seguridad. No quitar ese bloqueo sin reemplazar el mecanismo.

El equipo muestra al usuario Ventas1.0-546. Esto no verifica presencia ni ejecución de Cloud Pay Display. El usuario cree que usa el mismo comercio sandbox; falta contrastar MerchantID e inventario. ADB local disponible en Android/Sdk/platform-tools, pero adb devices no encontró equipos; no se cambió configuración ni se instaló APK. Para Cloud Pay Display no se requiere USB: sí conexión del dispositivo y caja con Clover Cloud.

## Preparación física pendiente del usuario

1. En el Flex, buscar **Cloud Pay Display** en Más herramientas/App Market. Instalarla si está disponible, abrirla y pulsar Start/Iniciar hasta la pantalla de bienvenida.
2. Si no aparece, registrar el mensaje y la región/comercio del Dev Kit; no sustituir por una APK de terceros ni por otro producto Pay Display sin confirmar el transporte.
3. Contrastar el MerchantID del sandbox con el configurado en RI POS; nunca enviar App Secret, tokens ni datos de tarjeta por chat.
4. Comprobar Remote Application ID (RAID) de la aplicación semiintegrada. Es distinto del AppID OAuth y del DeviceID. Elegir el dispositivo devuelto por el comercio, sin copiar el identificador de una caja diferente.

## Orden de implementación y aceptación

- [x] Confirmar uso como postnet, no cliente Android autónomo.
- [ ] Verificar Cloud Pay Display iniciado y comercio/RAID/dispositivo correctos.
- [ ] Adaptar OAuth/callback al aislamiento SaaS y verificar rechazo de state reusado, empresa ajena y configuración cambiada.
- [ ] Asignar dispositivo a caja desde administración, con permisos y restricción de exclusividad.
- [ ] Probar conexión y mensaje sin transacción financiera. Distinguir conectado de listo para cobrar.
- [ ] Persistir intención y referencia externa antes del envío. Mantener ID al reintentar y estados inciertos consultables; impedir cobro simultáneo con MP y cambios de importe durante una solicitud activa.
- [ ] Implementar envío/consulta/cancelación y comprobación por API del comercio de importe, moneda, referencia y estado. Evento de dispositivo no basta para confirmar venta.
- [ ] Confirmación de venta, stock y caja una sola vez, incluyendo efectivo combinado y recuperación de tickets tras reinicio.
- [ ] Prueba física sandbox de aprobado, rechazado, cancelado, timeout, respuesta perdida/reinicio, doble clic y pago mixto. No marcar aprobadas simulaciones como prueba real.

Usar ARS; acordar parámetros regionales de cuotas y pantalla de factura. No inventar número ARCA antes de que exista. Cloud Pay Display se mantiene como primera modalidad aprobada. La documentación REST Pay y Remote Pay no debe mezclarse: validar soporte regional/transporte antes de elegir implementación; el Remote Pay Cloud SDK documenta Latin America y requiere RAID.

## Fuentes oficiales consultadas el 16/12/2026

- [Cloud Pay Display: instalación e inicio](https://docs.clover.com/dev/docs/configuring-a-cloud-connection).
- [Remote Pay Cloud: configuración, RAID, estados y venta](https://docs.clover.com/dev/docs/cloud-sdk-v3).
- [Compatibilidad de Pay Display por región](https://docs.clover.com/dev/docs/pay-display-apps-support-matrix-by-devices-and-regions).
- [Parámetros regionales Argentina](https://docs.clover.com/dev/docs/regional-extras).

npm informa remote-pay-cloud4.1.2 y remote-pay-cloud-api4.0.5. Sólo se consultó metadata; no se añadieron dependencias ni se modificaron lockfiles compartidos. No se enviaron mensajes al Flex, pagos, cancelaciones ni consultas autenticadas a Clover en este diagnóstico. No hay integración física declarada como aprobada.

[Backlog de pagos existente](../../tasks/clover-multi-gateway-todo.md). [Especificación](../../SPEC-multiple-payment-gateways.md).


## Avance de preparación OAuth SaaS — 16/12/2026

Usuario instaló Cloud Pay Display y reportó bienvenida a La Rústica. Es consistente con la app iniciada; todavía no verifica conexión RI POS–Flex. Consulta SQL READ ONLY en Torito: sin filas Clover; no se extrajeron ni copiaron tokens.

Implementada en fuente la dirección OAuth específica de empresa: Clover:TenantPublicOrigin (origen HTTPS público configurado por operador, puerto443, sin ruta/query/credenciales) más /tenants/CODIGO/clover/callback. El origen nunca se deriva de Host/X-Forwarded-Host. Sin origen válido, Clover SaaS sigue bloqueado; el alias global permanece cerrado incluso con origen configurado. Empresas distintas usan rutas/contextos/base/claves existentes separados. Authorize y Launch usan la dirección correspondiente; el callback conserva state hash de un uso, vencimiento y chequeo de permisos/configuración. SaaS sin contexto ligado no vuelve al callback local. Acceso local conserva la URL anterior.

320 pruebas C# aprobadas, incluidas rutas reales del middleware con resolver falso y sin SQL, cabeceras host/tenant falsas, orígenes inválidos, falta de contexto y legado. Sin migración ni despliegue de esta modificación; Linux conserva00aa31bcc4a8 y el instalador0.3.0 anterior. No se afirma OAuth externo/físico probado. Antes de desplegar y habilitar: publicar HTTPS y registrar en la app Clover el redirect exacto de la empresa; no apuntar el túnel anterior a otro servicio sin revisar su uso local. Falta contrastar MerchantID, RAID y DeviceID, completar cobro/conciliación y probar el Flex.


## Retorno público desplegado — 16/12/2026

AppID/MerchantID suministrados por el usuario coinciden con la vinculación local. RAID recibido con formato developerId.appId. La consulta local se hizo READ ONLY; el token de acceso de octubre estaba vencido. Docker Desktop y sólo el contenedor existente de carnicerias_test_visual fueron iniciados para esa lectura, sin levantar cajas ni APIs locales. Se reutilizó sólo App Secret de la misma app, guardado cifrado en Torito; no se copiaron ni renovaron tokens OAuth de Windows. Archivos temporales de transferencia eliminados tras guardar. Torito espera una autorización OAuth nueva.

API y Bootstrap vigentes: f470414e9b58; release-20261216-05.tar.gz, SHA-256 f470414e9b584d5544e7e543fe9e9839813b53bb09798747016f97bf2c2f6fa5. El instalador sigue0.3.0; no se reconstruyó. Respaldo previo de ambas bases y claves con sufijo20261216T195245Z, TOC verificado; restauración no ensayada. API/worker healthy; Torito/PILOTO ready y17contenedores ajenos iguales, evidencia clover-before-20261216.json / clover-preflight-20261216.json / clover-final-verification-20261216.json. Main632c5c7 y cambios concurrentes intactos.

Origen Clover: https://clover-sandbox.nuestromundo.ar; callback SaaS /tenants/TORITO/clover/callback. Para el laboratorio, tools/clover-callback-relay.cjs escucha sólo127.0.0.1:5198 y reutiliza el túnel existente sin modificar su proceso/configuración. Sólo reenvía GET de ese callback al Linux con certificado validado; no cookies, encabezados de autorización, APIs de negocio ni otras empresas. /clover/status identifica el relay. Requiere que esta PC y el proceso estén disponibles: el traslado definitivo del ingreso público al Linux sigue pendiente. Configuración y CA pública en .local-backups/clover-runtime/; mantener privado cualquier futuro archivo de tokens. No exponer el puerto a la LAN.

Prueba pública versionada: python deploy/cloud-dev/verify-clover-callback.py. Comprueba estado inválido400, otro tenant404 y API404 sin emitir autorizaciones/pagos. 320C# y3pruebas del relay aprobadas, compilaciones Linux API/Bootstrap correctas. SDK oficial remote-pay-cloud4.1.2 y ws8.23.3 instalados sólo en .local-backups/clover-sdk, sin scripts ni cambios de lockfiles/dependencias de main o POS. Su instalación no equivale a una prueba de conexión.

Incidencias corregidas antes de declarar la ruta lista: release03 se detuvo antes de reemplazar API porque CloudLabInstallation exigía exactamente dos cajas; ahora admite adicionales legítimas y sigue validando ambas identidades/credenciales originales. Release04 permitió configuración SaaS, pero el sondeo público devolvió el portal200: faltaba registrar MapPublicCloverOAuthEndpoints en modo SaaS normal. Release05 lo corrige y la prueba HTTP pasó. Primer sondeo Python sin User-Agent obtuvo403 del ingreso público; con cliente identificado RI-POS-Lab/0.3 se conservaron las mismas aserciones y pasó, al igual que PowerShell. El helper privado de configuración guardó correctamente y cerró sesión, pero intentó interpretar JSON en el DELETE204; corregido el manejo de cuerpo vacío, sin repetir importación de secretos.

Enlaces OAuth de un uso y diez minutos se entregan al usuario, nunca se versionan con su state. El primer enlace quedó reemplazado durante la corrección; se generó otro tras el smoke correcto. Última captura del usuario: página sandbox Clover con botón Log in y carga pendiente, todavía antes de volver al callback. Indicado iniciar sesión y aceptar para el comercio correcto. No se ha declarado OAuth completado, mensaje visible en Flex ni pago integrado probado. Siguiente paso tras autorización: consultar inventario, identificar DeviceID del Flex y hacer conexión/mensaje sin cobro; luego continuar intención durable y aceptación financiera del backlog.


## Pausa solicitada — 16/12/2026, 17:14 Argentina

Usuario se traslada a su casa y apaga esta PC. Detener trabajo; no imputar espera del traslado. Código/documentación en feature, main intacta. Linux queda sin cambios de estado. El relay/túnel alojados en Windows dependerán de que esta PC vuelva a estar encendida y alcance10.10.0.7 (LAN o VPN); no se detuvo el SaaS Linux.

Bloqueo confirmado al retomar: Clover devuelve el error de redirect rechazado para https://clover-sandbox.nuestromundo.ar/tenants/TORITO/clover/callback, indicando URL inválida o host distinto de Site URL. El usuario llegó al comercio La Rústica y a la ruta de autorización /a/v2/...; ya no atribuir este caso sólo a demora/login. Petición del usuario “fijate” permitió leer únicamente la pestaña Clover: error verificado en DOM; no se modificó la configuración del proveedor ni se interactuó con otras pestañas. Consulta SQL de metadata previa: sin access token, por lo que no declarar OAuth conectado.

Próximo paso: revisar en la app Clover App Settings/Web Configuration el Site URL/redirect admitido y contrastar su host exacto con la URL canónica. Preparar el cambio concreto antes de aplicarlo; no quitar el aislamiento de empresa ni sustituirlo por un callback arbitrario. Después generar un enlace OAuth nuevo (el anterior venció), autorizar y consultar inventario/DeviceID. Quedan pendientes conexión/mensaje real al Flex y desarrollo/aceptación del cobro recuperable. No iniciar pagos al reanudar sin terminar esas verificaciones.

Usuario informa acceso al dominio rinformaticos para crear un host nuevo si resulta necesario. Opción a evaluar al retomar: clover-sandbox.rinformaticos.com.ar. No se creó DNS, certificado ni túnel. El host actual ya respondía; primero contrastar Site URL de Clover, porque cambiar DNS por sí solo no resuelve la discrepancia de redirect. Mantener pausa hasta que el usuario retome.


## Migración del ingreso al Nginx existente — 16/12/2026

Usuario solicita abandonar el túnel de la PC, confirma sólo443 público y crea A clover-sandbox.rinformaticos.com.ar →186.123.165.118 (DNS observado). Nginx host1.18 activo con tres sitios existentes; nueva configuración separada para el mismo servicio. Localizado helper cPanel/SitiosHispanos protegido y patrón de adapter de otro proyecto, sin leer/copiar sus credenciales ni modificarlos. Configuración y scripts propios preparados, no activados por el agente porque sudo requiere contraseña. [Activación, pruebas y renovación](../../deploy/cloud-dev/nginx/README.md).

Verificación real con Nginx temporal loopback: status/callback/rutas/métodos, TLS estricto y fallo al usar CA incorrecta;3unitarias scope DNS y sintaxis Bash/Python correctas. No equivale a certificado público emitido ni a activación/renovación probadas. API sigue usando origen anterior hasta validar el nuevo ingreso. Pendientes: ejecución sudo, Certbot DNS-01/dry-run, acceso externo, cambio de origen SaaS/Site URL de app, OAuth nuevo y luego DeviceID/conexión/cobro. Main se conserva.

### Prueba física completada — 16/12/2026

Diagnóstico ejecutado desde Linux con SDK oficial4.1.2: status=ready, connected=true, ready=true, messageSent=true, payments=false; POST y OPTIONS oficiales devolvieron200. Usuario confirmó se recibió. Se envió únicamente RI POS - Prueba de conexión sin cobro y se volvió a bienvenida; no venta, autorización, cancelación ni devolución financiera. Comercio de onDeviceReady contrastado antes del mensaje y conexión sin forceConnect. Contenedor temporal rootless/read-only eliminado al terminar. Token temporal privado eliminado del servidor y archivos auxiliares retirados del API; no exportado a Windows/Angular ni versionado. El API sigue con sus credenciales cifradas.

La copia inicial al tmpfs del API con docker cp no fue admitida; se utilizó entrada estándar dentro del contenedor, conservando readonly/noexec y sin reiniciar ni modificar el servicio. Primer helper .NET ajustado para validación específica y ejecución sólo Linux antes de publicar.

Pendiente: asignación persistida del dispositivo a caja, intención durable, envío/consulta/cancelación/verificación financiera y UI POS. La comunicación física aprobada no habilita todavía Clover como medio integrado.
