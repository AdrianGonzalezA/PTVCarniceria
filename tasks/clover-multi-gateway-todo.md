# Tareas propuestas: Clover y selección de pasarelas

**Estado:** aprobado. Referencia funcional: `SPEC-multiple-payment-gateways.md`. No sustituye `tasks/todo.md` ni `tasks/pos-todo.md`.

**Avance inicial del 13/10/2026:** se implementaron el modelo y migración aditiva de configuración OAuth por empresa, `state` persistido y de un solo uso, intercambio de token con Clover sandbox, validación de comercio/permiso, cifrado y panel administrativo para conectar el comercio. Docker Desktop volvió a responder; se inició el contenedor PostgreSQL existente y se aplicó la migración `20261013124143_AddCloverOAuth` **solo** a `carnicerias_test_visual`, sin crear ni reiniciar otra base. La API responde en `5197` y el proceso público en `127.0.0.1:5198` responde `/clover/status`, rechaza un callback no iniciado y oculta `/api/*`; el estado público también responde por `https://clover-sandbox.nuestromundo.ar/clover/status`. Se configuraron App ID/Merchant ID/App Secret en la UI y **se completó un callback OAuth real**. No se expusieron tokens ni secretos. La verificación de asociación del Dev Kit, la asignación del dispositivo por caja y los cobros Clover siguen pendientes. No se ejecutó la suite de integración que crea/reinicia otra base.

**Avance posterior sin Dev Kit (13/10/2026):** el diagnóstico ahora usa POST con validación de origen, y renueva automáticamente el par OAuth al vencer el access token. Antes de llamar a Clover reserva en la misma base un intento persistente; si la respuesta o el guardado son ambiguos, bloquea el reintento y requiere una nueva autorización, porque el refresh token es de un solo uso. El callback OAuth puede reemplazar esa reserva sin que una respuesta tardía pise las credenciales nuevas. La migración `20261013143200_AddCloverRefreshReservation` se aplicó solo a `carnicerias_test_visual`. Desde el API autenticado se hizo una consulta real: Clover respondió `verified`, el nuevo vencimiento quedó guardado y no se registró ningún cobro. El panel actualizado está abierto en Electron; el clic visual del usuario sigue pendiente. Pruebas puras: 41 .NET y 116 Angular; no se ejecutó la suite de integración que crea otra base. **Sin Dev Kit:** siguen pendientes emparejamiento físico, Cloud Pay Display y confirmación de pagos; Clover no figura como medio de cobro habilitado en el POS.

**Disponibilidad por caja (13/10/2026):** `GET /api/pos/payment-gateways` consulta sesión, caja y turno abiertos y ofrece solo los modos QR/Point de Mercado Pago configurados para esa caja, sin secretos ni IDs externos. En **Cobrar venta**, una caja no configurada no ofrece iniciar Mercado Pago; un cobro previo pendiente permanece visible y bloquea cambiar de medio aunque se haya retirado la configuración. Si falla la consulta, los medios manuales siguen disponibles, pero no se habilita un cobro integrado nuevo. Clover sigue excluido hasta verificar terminal y pagos. Pasan 43 pruebas .NET, 119 Angular y 53 Electron; build web/API y lint. Se revisaron visualmente ambos perfiles en Electron: Caja 1 con `cajero1` mostró QR y Point; Caja 2 con `visual-cashier` no ofreció Mercado Pago. No se inició ningún cobro. Los borradores de Gaseosa usados en ambas pruebas se cancelaron y las reservas volvieron al stock; el turno de prueba de Caja 2 se cerró con $0 y la sesión se cerró. No se ejecutó la integración automatizada que crea otra base.

**Inventario Clover sin Dev Kit (13/10/2026):** el administrador consulta mediante POST la lista oficial de dispositivos provisionados del comercio sandbox. El backend usa OAuth, valida el comercio y solo devuelve ID/nombre/modelo; no expone serial ni credenciales. Clover respondió `devices: []` en una consulta real, también comprobada visualmente en Administración dentro de Electron. Esto no prueba la instalación ni ejecución de Cloud Pay Display. Pasan 46 pruebas .NET, 120 Angular y 53 Electron; build Release de API, build web y lint. Sin equipo no se puede probar el cobro presencial de punta a punta.

## Corte 1 — Selección segura sin alterar Mercado Pago

### 1. Disponibilidad integrada por caja

- [x] API de solo lectura devuelve modos MP disponibles para empresa/caja/turno de la sesión; caja no configurada no ofrece MP. Contrato tipado sin secretos y prueba de aislamiento de empresa.
- **Dependencias:** ninguna. **Archivos probables (3):** `src/Carnicerias.Api/Payments/AvailableGatewayEndpoints.cs`, `src/Carnicerias.Api/Program.cs`, `tests/Carnicerias.ArchitectureTests/GatewayAvailabilityTests.cs`.
- **Verificación:** `dotnet test tests/Carnicerias.ArchitectureTests/Carnicerias.ArchitectureTests.csproj --configuration Debug --no-restore`; respuesta para caja configurada/no configurada y empresa ajena.

### 2. Selector exclusivo en Cobrar venta

- [x] La UI presenta ninguna/MP disponible, conserva QR/Point como submodo y permite quitar selección antes de enviar. Orden MP activa o incierta bloquea cambio, aunque el usuario cierre/reabra el diálogo. Caja 1 con MP y Caja 2 sin MP revisadas visualmente en Electron.
- **Dependencias:** 1. **Archivos probables (4):** `src/Carnicerias.Web/src/app/core/sales/payment-gateway-client.ts`, `src/Carnicerias.Web/src/app/features/pos/pos-page.ts`, `pos-page.html`, `pos-page.spec.ts`.
- **Verificación:** `npm test --prefix src/Carnicerias.Web -- --watch=false`; inspección de checkout **dentro de Electron** con MP configurado y sin configurar.

### Control A

- [ ] Compila API y frontend, pruebas no destructivas verdes, flujo MP QR/Point existente intacto y sin dos pasarelas elegibles a la vez.

## Corte 2 — Clover configurado pero sin iniciar pagos

### 3. Persistencia de configuración Clover

- [x] Modelo por empresa y vínculo caja–dispositivo con restricciones de unicidad; credenciales OAuth cifradas, fecha de vencimiento/estado, migración **aditiva** revisada para la única base de desarrollo.
- **Dependencias:** 1. **Archivos probables (5):** `src/Carnicerias.Infrastructure/CloverGatewaySettings.cs`, `PlatformAccessDbContext.cs`, `Migrations/<fecha>_AddCloverSettings.cs`, su `Designer.cs`/snapshot de EF, `tests/Carnicerias.ArchitectureTests/CloverSettingsTests.cs`.
- **Verificación:** pruebas puras de validación/cifrado y `dotnet build Carnicerias.sln --configuration Debug --no-restore`; revisar SQL antes de aplicar solo en `carnicerias_test_visual`.

### 4. API de administración y autorización OAuth

- [ ] Un administrador conecta/desconecta el comercio sandbox, consulta estado sin ver secretos y asigna dispositivo a caja. El callback OAuth valida `state`, comercio y permiso; solo la API conoce access/refresh token.
- **Dependencias:** 3. **Archivos probables (4):** `src/Carnicerias.Api/Payments/AdminCloverSettingsEndpoints.cs`, `CloverOAuthClient.cs`, `Program.cs`, `tests/Carnicerias.ArchitectureTests/CloverOAuthTests.cs`.
- **Verificación:** pruebas de `state` inválido, token vencido, acceso sin permiso y caja ajena; build de API. Si Clover exige callback HTTPS accesible, consignar ese requisito antes de E2E.

### 5. Configuración Clover en Administración

- [x] Administrador ve estado OAuth/vencimiento y vincula Dev Kit por caja; no aparecen tokens ni secretos en Angular. Mercado Pago sigue editable en la misma sección.
- **Dependencias:** 4. **Archivos probables (4):** `src/Carnicerias.Web/src/app/core/admin/admin-payment-gateway-client.ts`, `src/Carnicerias.Web/src/app/features/admin/payment-gateways-page.ts`, `payment-gateways-page.html`, `payment-gateways-page.spec.ts`.
- **Verificación:** pruebas frontend de guardar, error, permiso y ausencia de secretos; recorrido de administración y disponibilidad del POS en Electron.

### Control B

- [ ] Clover solo aparece en las cajas habilitadas y con configuración válida; todavía no es seleccionable para solicitar pago si el cliente de cobro no está listo.

## Corte 3 — Cobro Clover recuperable

### 6. Intención Clover durable

- [ ] Entidad/tabla propia con proveedor, borrador/caja/turno/importe ARS, `externalPaymentId` e idempotencia persistidos **antes** de llamar afuera; una intención activa por borrador y transición de estados válida.
- **Dependencias:** 3. **Archivos probables (5):** `src/Carnicerias.Infrastructure/CloverPaymentIntent.cs`, `PlatformAccessDbContext.cs`, `Migrations/<fecha>_AddCloverIntents.cs`, su `Designer.cs`/snapshot, `tests/Carnicerias.ArchitectureTests/CloverPaymentIntentTests.cs`.
- **Verificación:** transiciones, unicidad/reintento y generación de migración revisados; nunca crear otra base para probar.

### 7. Cliente HTTP Clover Cloud aislado

- [ ] Cliente con URL oficial restringida, OAuth API token y cabeceras requeridas; dinero interno decimal convertido a centavos enteros. Parsea/valida respuesta y consulta por ID externo; timeout queda incierto.
- **Dependencias:** 4, 6. **Archivos probables (3):** `src/Carnicerias.Api/Payments/CloverPayDisplayClient.cs`, `CloverContracts.cs`, `tests/Carnicerias.ArchitectureTests/CloverPayDisplayClientTests.cs`.
- **Verificación:** `HttpMessageHandler` simulado para pago/consulta, datos discordantes, errores HTTP, payload malformado, reintento con mismo ID y respuesta tardía.

### 8. Endpoints solicitar y recuperar

- [ ] La API crea la intención antes del POST a Clover, impide iniciar con orden MP activa, recupera por borrador al reiniciar y consulta automáticamente sin convertir timeout en rechazo/aprobación.
- **Dependencias:** 6, 7. **Archivos probables (3):** `src/Carnicerias.Api/Payments/CloverPaymentEndpoints.cs`, `Program.cs`, `tests/Carnicerias.ArchitectureTests/CloverPaymentEndpointTests.cs`.
- **Verificación:** pruebas de autorización, aislamiento, importes, doble clic y recuperación con proveedor simulado; build API.

### 9. Cancelación o conciliación antes del cambio

- [ ] Cancelar cuando Clover lo permita, consultar después y liberar el cambio solo con estado final no aprobado. Si Clover ya aprobó o responde incierto, la intención sigue visible y bloquea otro proveedor.
- **Dependencias:** 8. **Archivos probables (3):** `src/Carnicerias.Api/Payments/CloverPaymentEndpoints.cs`, `CloverPayDisplayClient.cs`, `tests/Carnicerias.ArchitectureTests/CloverPaymentEndpointTests.cs`.
- **Verificación:** pruebas de cancelable, aprobado, incierto y cancelación fallida; nunca emitir segundo ID externo por reintento.

### Control C

- [ ] Solo simulaciones: solicitar/consultar/cancelar/resumir sobreviven a corte de conexión; sin Dev Kit no se declara validación de un pago real.

## Corte 4 — Venta, historial y Electron

### 10. Confirmación transaccional con Clover

- [ ] `PaymentMethod.Clover` y vínculo `CloverIntentId` aditivos; la API exige aprobación del mismo importe/borrador/caja/turno, rechaza pago externo omitido o pendiente y confirma venta/caja/stock una sola vez.
- **Dependencias:** 8, 9. **Archivos probables (4):** `src/Carnicerias.Domain/Sales/PaymentSettlement.cs`, `src/Carnicerias.Api/Sales/SaleConfirmationEndpoints.cs`, `src/Carnicerias.Infrastructure/PlatformAccessDbContext.cs`, `tests/Carnicerias.ArchitectureTests/CloverSaleConfirmationTests.cs`.
- **Verificación:** pruebas de efectivo+Clover, dos proveedores, monto discordante, doble confirmación y aprobación previa a caída; migración aditiva si hace falta persistir referencia.

### 11. POS Clover y recuperación de tickets A–D

- [ ] Cliente tipado y panel Clover con solicitar/consultar/cancelar, estado pendiente/acreditado e indicación de dispositivo. Polling limitado al diálogo; al reabrir ticket o Electron se recupera la intención exacta. Sin confirmación, no se cierra venta.
- **Dependencias:** 2, 8, 9, 10. **Archivos probables (5):** `src/Carnicerias.Web/src/app/core/sales/clover-client.ts`, `src/Carnicerias.Web/src/app/core/sales/sale-draft-client.ts`, `src/Carnicerias.Web/src/app/features/pos/pos-page.ts`, `pos-page.html`, `pos-page.spec.ts`.
- **Verificación:** pruebas frontend de selección/deselección, importe mixto, estados inciertos, reconexión y ticket A–D; recorrido visual exclusivamente en Electron.

### 12. Lecturas y documentación final

- [ ] Historial, resumen de caja y recibo identifican Clover, sin confundirlo con tarjeta manual ni romper Mercado Pago; documentar configuración, operación, incidencias y pruebas pendientes.
- **Dependencias:** 10, 11. **Archivos probables (hasta 5 por subcorte):** `src/Carnicerias.Api/History/AdminHistoryEndpoints.cs`, `src/Carnicerias.Api/Customers/AdminAccountEndpoints.cs`, `src/Carnicerias.Web/src/app/features/pos/pos-page.html`, documentación operativa y pruebas enfocadas.
- **Verificación:** build .NET/Angular/Electron, lint, pruebas no destructivas y venta simulada completa en Electron; revisar diff y no incluir secretos ni archivos de usuario.

### Control final

- [ ] Se cumplen los cinco criterios de `SPEC-multiple-payment-gateways.md`; migraciones y código conservados; solo `carnicerias_test_visual` usada. Documentar explícitamente integración PostgreSQL no ejecutada si la suite necesita otra base.
- [ ] Con cuenta/app/Dev Kit disponibles, ejecutar cobro sandbox aprobado y rechazado; contrastar estado Clover–POS–venta. Sin Dev Kit, dejar esta prueba **pendiente**, nunca reemplazarla por una aprobación simulada presentada como real.


## Reanudación con Flex4 físico — 16/12/2026

Usuario confirma terminal de cobro de Windows, modo desarrollador y puesto sandbox; cree que es el comercio anterior. Muestra Ventas1.0-546; Cloud Pay Display instalado/iniciado todavía por confirmar. Sin dispositivo ADB detectado, sin necesidad de USB para Cloud. SaaS tiene bloqueo adicional de callback global: resolver aislamiento antes de habilitarlo. No hay pagos ni prueba física completada. [Puesta en marcha y aceptación](../documentacion/despliegue/clover-flex-4-sandbox.md).

16/12, segundo avance: Cloud Pay Display iniciado según bienvenida reportada por usuario. Torito sin credenciales Clover según lectura SQL. Preparado retorno OAuth SaaS por empresa en fuente, cerrado por defecto hasta configurar origen público canónico;320C# correctas. No desplegado, sin cobros ni vinculación real nueva. MerchantID y Remote Application ID pendientes del usuario.

16/12, retorno desplegado: API/Bootstrapf470414e9b58, relay público de laboratorio activo, App Secret cifrado en Torito y nueva autorización pendiente del usuario. Identificadores coinciden con La Rústica local; tokens locales no trasladados. 320C#,3relay y smoke público400/404/404 correctos. Corregidos límite rígido de dos cajas y registro faltante del callback SaaS. No hay cobro Clover habilitado, DeviceID aún por consultar tras OAuth. Ver guía de puesta en marcha para límites y evidencia.

16/12, ingreso Linux: DNS clover-sandbox.rinformaticos.com.ar creado, sólo443. Preparados host para el Nginx existente, adaptador DNS-01 cPanel con scope único, activación y timer de renovación propios; pruebas Nginx real aislado y3unitarias correctas. Activación privilegiada y emisión aún pendientes del operador (sudo solicita contraseña), no declaración de OAuth/cobro listo. [Procedimiento](../deploy/cloud-dev/nginx/README.md).

16/12, ingreso y OAuth confirmados: host Linux activo, emisión/renovación DNS-01 y servicio Snap correctos (Result=success/ExecMainStatus=0), origen SaaS actualizado y OAuth conectado con inventario. Núcleo de prueba sin cobro con5pruebas correctas; conexión/mensaje físico y flujo financiero aún pendientes. Main preservada.

16/12, prueba física de comunicación APROBADA: ready y mensaje sin cobro desde Linux, confirmados por usuario. Sin forceConnect, comercio validado, token temporal eliminado. Quedan asignación por caja y aceptación financiera completa.

16/12, asignación por caja desplegada: empresa de sesión, inventario real validado, RAID/AppID coincidentes, FK empresa/sucursal/caja y exclusividad comercio/dispositivo. Centro Caja1 asignada; Norte sin asignación y duplicado409 comprobado.326C#/388Angular, lint/build y5recuperación correctos. Ambas bases autorizadas migradas con respaldo; main/base Windows intactas. No activa cobros. Antes de habilitar pagos implementar guard de asignación con intención activa e impedir que una respuesta incierta permita cambiar terminal. Servicio persistente para SDK Cloud sustituirá al diagnóstico temporal; no tratar el SDK como un POST REST de pago.

Corte4 administrativo: OAuth/estado/inventario/asignación están implementados; la acción explícita de desconectar/revocar del comercio queda pendiente y por ello no se marca completo todo el punto4.


16/12, circuito SaaS de cobro implementado y desplegado: intención durable/SDK persistente/consulta-cancelación/recuperación, selector exclusivo y confirmación transaccional única. Guard contra cambiar credenciales/asignación con operación activa.332C#/391Angular/178Electron/12servicio correctos. Prueba física sin tarjeta $1.600 recibida; reinicio y cancelación conservan referencia, cero ventas, stock y caja intactos. No hay aceptación financiera completa: falta tarjeta o datos regionales de Fiserv para aprobado/rechazado/mixto/duplicado y respuesta perdida posterior a aprobación. Devolución automática Clover pendiente. Ver guía vigente; los cortes previos sin cobros son históricos.


16/12 noche: corregido ticket rechazado/reopen-unpaid con auditoría; borrador usuario21509 recuperado intacto. Retirado combo de reemplazo, selección superior conservada; cancelación terminal explícita verificada antes de liberar. QR API preparado con contrato oficial03/11/2026, modalidad durable, REST Cloud/serial/idempotencia/customTenderRequired y proof específico. NO habilitado: usuario no tiene Pagos QR/AppMarket y proveedor devuelve cero tenders Fiserv. Pendiente habilitación regional y prueba real de interoperabilidad, escaneo/aprobado/cancelado. También pendiente vincular pagos autónomos de Ventas por ID único y gestionar tarjeta externa offline como pendiente de autorización; nunca equiparar captura offline a cobro autorizado.333C#/391Angular/19Node correctos. Main intacta.
