# Laboratorio SaaS — empresas y micrositios

Actualizado: **17/12/2026**. Rama: `feature/ArquitecturaNubeSASS`. Torito/PILOTO online, Superadmin, base por empresa, micrositios e instalador Windows con activación operativos. No es una versión productiva.

## Estado actual: La Rústica migrada

La Rústica ya opera como tenant independiente RUSTICA en [su portal](https://10.10.0.7:18444/empresas/RUSTICA/), con Alta Cordoba y cajas A/B/C. Usuarios originales y contraseñas conservados, administrador adicional saas-admin; clave en archivo privado local. Clover asignado exclusivamente a Caja A. [Guía de migración, verificación, respaldos y límites](../../documentacion/despliegue/migracion-la-rustica-saas-20261217.md).

Torito se conserva como demo con CUIT ficticio e integraciones deshabilitadas, sin Clover asignado. PILOTO permanece independiente. Las descripciones de integraciones compartidas y datos iniciales de Torito que siguen son antecedentes de su preparación, anteriores al corte del 17/12; no representan su configuración actual. API/Bootstrap actuales: f40be138a611.

Desde el checkout de feature: node tools/Start-RusticaSaas.cjs a (también b/c/--check). Usar ahora RUSTICA para ventas, sin alternar escrituras con La Rústica local. Diez comprobantes antiguos ya carecían de detalle fiscal en origen; se conserva esa limitación y queda recuperación en backlog.

## Antecedente: preparación inicial de Torito

| Componente | Estado |
| --- | --- |
| API y portal Linux | [https://10.10.0.7:18444](https://10.10.0.7:18444), HTTPS, contenedor saludable |
| Empresa | Carnicerías Torito, código de acceso `TORITO` |
| Sucursales y cajas | Sucursal Centro / Caja 1; Sucursal Norte / Caja 1 |
| Catálogo | 122 productos activos, siete categorías, 210 códigos alternativos, 122 precios y 122 reglas de IVA; dos tasas |
| Origen autorizado | Catálogos actuales de La Rústica, leídos en transacción de sólo lectura; IDs nuevos en destino |
| Stock inicial | 100 kg/unidades ficticios por producto y sucursal; 244 movimientos de apertura propios, sin copiar existencias |
| Integraciones | Certificado ARCA homologación, padrón de producción y Mercado Pago reprotegidos con claves del tenant |
| Vinculación Mercado Pago | La única caja externa configurada en origen se asignó explícitamente a Centro. Norte requiere otra vinculación válida o reasignación controlada; no se inventó ni duplicó un identificador físico |
| Roles | Administrador de empresa; `caja-centro` y `caja-norte` limitados a su sucursal, sin permisos administrativos adicionales |
| Perfil fiscal | Conserva CUIT/emisor/punto 99 de La Rústica para reutilizar su homologación; Torito es la identidad comercial del laboratorio |
| Historial | Sin ventas, clientes, deudas, comprobantes ni reintegros copiados |

El usuario confirmó que se opera **Torito o La Rústica, un entorno a la vez**. Comparten integraciones; el traslado no convierte ARCA en productivo ni crea nuevas cuentas de Mercado Pago. Clover no estaba configurado en origen y no se inventó una conexión.

## Probar desde esta computadora

Los usuarios y contraseñas están en el archivo privado local:

`C:\Proyectos\Carnicerias\.local-backups\clouddev\.secrets\acceso-torito.txt`

Esa carpeta tiene herencia de permisos deshabilitada y acceso para el usuario Windows y SYSTEM. Los secretos no se publican en Git ni en los logs. Las credenciales de terminal se entregan al proceso de caja mediante entorno y luego se conservan con safeStorage en perfiles nuevos.

Desde `C:\Proyectos\Carnicerias`:

```powershell
node tools\Start-ToritoCloudLab.cjs --check
node tools\Start-ToritoCloudLab.cjs centro
node tools\Start-ToritoCloudLab.cjs norte
```

`--check` sólo comprueba disponibilidad, certificado y perfil. Los otros comandos abren la caja elegida. En esta implementación se prepararon los perfiles y se verificó la red de Electron sin abrir ventanas; la validación visual y de periféricos queda al usuario.

La aplicación nativa está congelada en `.local-backups/clouddev/native`, con nombre `carnicerias-saas-lab` y perfiles `caja-torito-centro` / `caja-torito-norte`. No reutiliza los perfiles ni binarios de La Rústica. Para probar permisos administrativos o devoluciones, usar admin en la caja; los permisos adicionales del cajero se habilitan desde administración.

El portal de Chrome usa un certificado propio de laboratorio. Puede requerir aceptar su aviso de confianza para esa dirección. La caja usa una huella SHA-256 explícita por perfil, comprueba SAN y vigencia, y no instala una raíz global en Windows.

## Recursos aislados del Linux

| Recurso | Valor |
| --- | --- |
| Host / acceso | RI-VM, `usuario@10.10.0.7:22`, llave local existente |
| Directorio privado | `/home/usuario/carnicerias-saas-dev`, modo 0700 |
| Proyecto Docker | `carnicerias-saas-dev` |
| Contenedores | `carnicerias-saas-dev-db`, `carnicerias-saas-dev-api`, `carnicerias-saas-dev-provisioner` |
| Base / volumen | `carnicerias_saas_dev` / `carnicerias-saas-dev-pgdata` |
| Red | `carnicerias-saas-dev-net`, bridge propio |
| SQL | Sólo loopback Linux `127.0.0.1:55434`; por túnel SSH desde otro equipo |
| PostgreSQL | 18.7 bookworm, digest fijado en Compose; montaje v18 en `/var/lib/postgresql` |
| Roles SQL | Owner para migraciones y `carnicerias_saas_app` para ejecución, sin superusuario, crear bases ni roles; runtime sin DDL y sólo lectura sobre el vínculo tenant/empresa |
| Recursos | DB/API/worker: cada uno 512 MiB y 0,5 CPU, sin swap adicional |
| API | Usuario 1000, filesystem de sólo lectura, sin capabilities, no-new-privileges, temporales limitados |
| Claves | `.secrets/data-protection`, persistentes por tenant; tickets ARCA cifrados en `/keys/wsaa-tickets` |
| Credenciales SQL/TLS | Archivos privados del servidor; no variables de entorno con contraseñas ni valores en Compose |
| Artefacto desplegado | `59b08f8b20646c83490d979795745f41141e3fba6a539ab010434d06f9f795ce` |
| Imagen API | `carnicerias/saas-api:59b08f8b2064` |

El servidor compartido tiene 2 CPU y aproximadamente 5,8 GiB de RAM. Los límites sirven para el laboratorio; no son capacidad comercial. No ejecutar compilaciones pesadas allí durante la preparación de la demo. .NET y Angular se publicaron desde Windows en carpetas de salida independientes.

## Despliegue y reintentos

1. `compose.yaml`, `init/10-owner.sh` y `bootstrap.py` inicializan exclusivamente la instancia PostgreSQL autorizada. No borran ni reinician otras bases.
2. Publicar API y herramienta Bootstrap para `linux-x64`, framework-dependent, con SDK del repositorio y salidas independientes. Publicar Angular en modo producción y copiar su carpeta browser a `api/wwwroot`.
3. Preparar un archivo tar.gz con `Dockerfile`, carpetas `api/`, `bootstrap/`, `catalog.json` y el sobre inmutable `integrations.sealed.json`. Excluir appsettings.Development y secretos en claro. El Dockerfile sólo agrega runtime/fuentes y copia artefactos; no compila en el host compartido.
4. Transferir el paquete por SSH al directorio privado y verificar su SHA-256.
5. Allí ejecutar `python3 deploy-application.py <archivo> <sha256> <UUID-caja-MP-origen>`. Los parámetros usados están también en `.local-backups/clouddev/deployment-args.json`, fuera de Git.
6. `node tools/Prepare-ToritoCloudLab.cjs` prepara/actualiza los perfiles Windows desde la feature, después de compilar su salida nativa independiente y tener el bundle web publicado.

El script valida host/IP, rutas, tipos de entradas del paquete, huella y marcador de release. Genera secretos sólo si faltan en la primera instalación; no regenera contraseñas de una base existente.

`seed-cloud-lab` ejecuta migraciones **sólo en la base Linux autorizada**, crea Torito y remapea los catálogos. La identidad tenant/empresa se persiste en `saas_control.tenant_installations`. Un reintento comprueba empresa, sucursales, cajas y hashes de las credenciales antes de devolver éxito. El manifiesto se crea 0600 dentro de un directorio 0700. Ante un fallo entre archivo y SQL, se conserva evidencia y se exige recuperación explícita; no hay atomicidad entre ambos almacenes.

La exportación de integraciones abre el origen en sólo lectura y cifra en memoria con RSA-OAEP SHA-256 + AES-256-GCM para una clave exclusiva del Linux. Allí se vuelven a proteger los valores con Data Protection del tenant. No se copian claves de Data Protection de Windows ni PFX en claro al repositorio. Se valida la correspondencia de la caja de Mercado Pago y el descifrado antes del commit.

Las releases siguientes reutilizan el **mismo sobre cifrado inicial**. Un export nuevo de los mismos valores tiene otra huella y se rechaza: la rotación de credenciales es una operación separada todavía pendiente, no una actualización implícita del despliegue.

## Operación y demo

Para arrancar/reconciliar sólo esta instancia de base: `python3 bootstrap.py`. Para detener sólo la aplicación cloud:

```sh
cd /home/usuario/carnicerias-saas-dev
docker compose --env-file application.env -f compose.yaml -f compose.application.yaml stop api
```

No detener Docker globalmente, no ejecutar prune y no eliminar volúmenes. La base de la demo sigue siendo `carnicerias_test_visual`, puerto Windows 55433. Se inició su contenedor existente con autorización del usuario para leer el catálogo; no se escribieron datos de negocio ni se alteraron sus perfiles/configuración. Main permanece en 6693dfd.

El despliegue conserva el interruptor `CloudTenant__IntegrationsEnabled`; si no existe, comienza apagado. Un operador puede elegir `CARNICERIAS_LAB_INTEGRATIONS=true|false` al ejecutar el despliegue. Para esta primera prueba se habilitó expresamente true según el pedido del usuario. Al apagarlo, todos los clientes HTTP de fábrica rechazan llamadas salientes, además del filtro de rutas. Los endpoints de fabricante/federación quedan bloqueados en la instancia de tenant.

Las sesiones/tickets ARCA tienen vigencia propia. Cerrar una caja no revoca el ticket del otro servidor. Si aparece autenticación ya vigente al alternar entornos, conservar el diagnóstico y coordinar reutilización segura o vencimiento; no solicitar repetidamente tickets ni emitir para comprobar una conexión.

## Certificado de laboratorio

El certificado vence a los 30 días; health verifica su cadena local, nombre y vigencia. Cuando le queda menos de un día, un despliegue exige coordinación explícita mediante `CARNICERIAS_LAB_ROTATE_TLS=true`; no rota silenciosamente la huella de las cajas.

Procedimiento: cerrar ambas cajas de Torito, renovar con el despliegue controlado, ejecutar Prepare-ToritoCloudLab, volver a abrir ambas y comprobar HTTPS antes de operar. La actualización del perfil no cambia la huella en una caja ya abierta. Para producción se necesita DNS/TLS confiable y distribución/rotación de certificados del instalador; este procedimiento es de laboratorio.

## Evidencia y límites del 10/12

- 194 pruebas C# aprobadas; 149 nativas, incluidas siete de certificado. Mutación del destino SQL detectada y código restaurado.
- Compilaciones API/Bootstrap Linux y portal correctas. Angular conserva avisos previos de tamaño de dos estilos y dependencias CommonJS; no se cambiaron presupuestos ni paquetes.
- Base/rol persistieron al recrear sólo el contenedor nuevo. Bootstrap y despliegue completos repetidos sin duplicar empresa, catálogo ni credenciales.
- HTTPS con CA de laboratorio, portal, login admin, dos sucursales, catálogo y restricciones de cada terminal comprobados por HTTP.
- Credenciales PFX accesibles y vigentes al cargarlas en Linux; Mercado Pago reprotegido y legible. No se emitieron comprobantes, cobros, consultas de padrón a ARCA ni reintegros para validar.
- Prueba de Chromium net.fetch con huella/SAN/vigencia correcta, sin ventanas ni uso de periféricos. No se declara aceptación visual.
- Los 17 contenedores que ya existían en el Linux mantuvieron ID, estado, inicio y contador de reinicios.
- Evidencia privada del host: `before-containers.json`, `verification.json`, `application-verification.json`.
- Respaldo inicial: `backups/torito-20261210T142645Z.dump` y paquete privado de claves correspondiente. Se verificó el índice del dump; **restauración real y respaldos automáticos pendientes**. Ambos están en el mismo host, sin redundancia externa.

Los avisos de dependencias se evaluaron en [el registro de revisión](../../documentacion/desarrollo/revision-dependencias-saas-2026-12-10.md). No se actualizaron instalaciones compartidas con la demo.

Pendiente: separación física del control, réplicas/balanceador con coordinación distribuida, dominios propios, instalador de caja, journal offline/sincronización, contingencia fiscal, observabilidad y soporte remoto. Superadmin, provisión, micrositios y segunda base ya están implementados y verificados en laboratorio. Ver [roadmap](../../documentacion/arquitectura/roadmap-saas-nube-y-continuidad.md).

## Historial

- 10/12, infraestructura inicial: b2c2b9b creó una base vacía aislada con credenciales/recursos propios.
- 10/12, primer despliegue online: se aprovisionó Torito, copiaron catálogos autorizados y trasladaron integraciones cifradas; se prepararon perfiles separados y verificaciones sin ventanas. Se actualiza este documento para que no confunda el estado inicial vacío con el actual.

Referencias: [PostgreSQL oficial](https://hub.docker.com/_/postgres), [secretos Compose](https://docs.docker.com/compose/how-tos/use-secrets/), [Data Protection](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-10.0), [verificación de certificados Electron](https://www.electronjs.org/docs/latest/api/session#sessetcertificateverifyprocproc).

## Corrección de arranque — 10/12/2026

El nombre acentuado de la aplicación generaba un User-Agent que Electron convertía a U+FFFD al construir encabezados de peticiones secundarias del protocolo app. El documento inicial podía cargar, pero el módulo JavaScript fallaba con ByteString y dejaba la caja en blanco. Se normaliza únicamente el encabezado a ASCII antes de crear la ventana; no se cambia el nombre visible, credenciales ni perfiles.

Se reprodujo el fallo exacto en Chromium sin ventana, cargando documento, módulo y fetch a API simulada. La prueba versionada protocol-user-agent-smoke.cjs falla con --raw-agent y pasa aplicando la normalización; no inspecciona DOM ni ventanas del usuario. 152 pruebas nativas y compilación aprobadas. Se actualizó sólo la salida nativa Torito y se volvió a iniciar Centro después de que el usuario cerró la ventana blanca. Aceptación visual a cargo del usuario. Main y los servicios de la demo se conservan.

## Historial: directorio persistente — 10/12/2026

Torito tiene un registro en `saas_control.tenant_directory`, dentro de la única base Linux autorizada. Identifica tenant, empresa, código, nombre y CUIT emisor; contiene referencias lógicas a recursos, versión de esquema, estado técnico, revisión y fechas. No almacena conexiones, claves ni certificados. El CUIT queda ligado a esta identidad; cambiarlo desde configuración fiscal devuelve 409 sin guardar. No define políticas comerciales de suscripción.

El despliegue ejecuta `register-cloud-tenant /private/installation.json` con el propietario, después verifica permisos y habilita `CloudTenant__DirectoryEnabled=true`. Repetir datos idénticos conserva revisión y fechas; no sustituye identidad/recursos ni reactiva un registro no disponible. El rol runtime sólo lee directorio, vínculo e historial de migraciones; no escribe metadatos de control.

La API compara estado, referencias esperadas, empresa activa, vínculo, CUIT y migración registrada/aplicada/compilada antes de atender rutas de datos, incluidas las rutas OAuth Clover. Inconsistencia devuelve 503 y readiness falla. Administración puede consultar sólo su registro mediante `GET /api/admin/cloud-tenant`, con permiso OrganizationManage; muestra identidad pública y disponibilidad efectiva, sin CUIT, referencias ni secretos. El cajero recibe 403. No existe listado global ni provisión HTTP.

**Estado histórico al cerrar D1–D4:** la API seguía dedicada a Torito. La actualización R1 siguiente incorpora selección por ruta y autenticación por tenant; no basta con enviar un header de empresa.

Evidencia: 223 pruebas C#, publicación API/Bootstrap Linux, registro/reintento y rechazo de conflicto, lectura runtime de esquema/directorio y denegación de INSERT/UPDATE/DELETE, admin/cajeros, rechazo de cambio CUIT, catálogo de 122 productos/siete categorías y aislamiento entre sucursales. Sin llamadas externas ni ventas/emisiones/reintegros de validación. Los 17 contenedores anteriores mantienen identidad, estado, inicio y reinicios. La caja abierta no se cerró ni se relanzó.

Release al cerrar ese incremento: `carnicerias/saas-api:5f634ef818b3`; artefacto `release-20261210-04.tar.gz`, SHA-256 `5f634ef818b3e66c6981616bd8d82409f202f83cd2dedcce230ee9845debf375`. Certificado, claves y credenciales se conservaron. Respaldo previo: `backups/torito-20261210T153804Z.dump`, índice verificado y paquete privado de claves; restauración real/automatización pendientes. Evidencia adicional del host: `directory-sql-verification.json` y `directory-http-verification.json`.

Verificación repetible, sólo en el Linux y entorno autorizados:

```sh
python3 verify-directory-sql.py
python3 verify-directory-http.py
```

Estos scripts usan archivos privados existentes sin imprimir credenciales; prueban metadatos de control y sesiones de comprobación, sin emitir/cobrar. La prueba SQL de conflicto usa un manifiesto temporal inválido, verifica rechazo y lo elimina; no crea otro tenant ni base.

La primera ejecución falló antes de sustituir la API: EF interpretaba llaves de regex del DDL como formato compuesto. La herramienta ahora envía ese recurso estático mediante DbCommand literal; los valores variables siguen parametrizados. Se repitió el despliegue con éxito. La recuperación restaura la imagen anterior si la validación o arranque falla o agota su tiempo; se revisó el código, sin inyectar caídas en la instancia usada por el usuario. Ver [checklist del incremento](../../tasks/saas-directorio-tenants-todo.md).

## Historial: enrutamiento de API R1 — 10/12/2026

Ruta canónica: `/tenants/TORITO/api/...`. La API valida código, busca el registro central con conexión de control independiente y resuelve sólo recursos de la allowlist privada `.secrets/tenant_resources`, montada como secreto. `CloudTenant__RoutingEnabled=true` y `CloudTenant__ResourcesFile=/run/secrets/tenant_resources` activan el modo. La allowlist contiene referencias y ubicaciones del servidor, sin contraseñas. Los secretos se leen al construir el router; cambios requieren despliegue/reinicio controlado. Un recurso inválido o compartido con otra empresa no recurre a otra conexión.

El DbContext es de la petición y se crea después de fijar su tenant; el contexto no admite reemplazo. Se comparan registro central, registro local, empresa, CUIT, referencias y esquema. Las sesiones y credenciales de caja se consultan en ese destino y se restringen por CompanyId. Las cookies explícitas se cifran con el proveedor del tenant y usan Path `/tenants/TORITO/api`, HttpOnly, Secure y SameSite Strict. Cerrar sesión elimina exactamente ese Path. Cambiar código en el login o enviar headers de empresa no cambia el destino.

`/api` permanece como alias fijo de Torito para el portal y cajas ya abiertas. Conserva sus cookies y perfiles. Las rutas explícitas no sirven el portal HTML: el selector multiempresa del portal y el aprovisionamiento de clientes con ruta propia siguen pendientes. La ruta no reemplaza autorización y no se usa para alojar contenido activo arbitrario de clientes en el mismo origen.

Las claves DP se reutilizan por tenant con discriminador `Carnicerias.Cloud.<TenantId>`. Los servicios ARCA enrutados pertenecen a la petición y guardan tickets/bloqueos persistentes en el keyring de su tenant; no comparten tickets entre empresas ni renuevan por perder caché en memoria. La fábrica HTTP comprueba el interruptor de integraciones del request actual, también con handlers reutilizados. No hay llamadas de fondo sin tenant autorizado.

Clover mantiene un callback global fijo en la implementación anterior y no estaba configurado: se bloquean sus rutas en modo enrutado hasta adaptar su retorno. Para Mercado Pago, cada instalación debe usar su URL de webhook con ruta canónica y su cuenta/vinculación correspondiente. No se buscan órdenes recorriendo todas las bases. Compartir una cuenta externa entre empresas requiere resolver primero la entrega de notificaciones (R2); el receptor actual confirma órdenes desconocidas sin modificar datos.

Health global `/api/health/ready` comprueba control; el campo tenant identifica el alias configurado y no garantiza salud comercial. Health específico `/tenants/TORITO/api/health/ready` comprueba identidad, esquema, empresa y acceso a integraciones. El despliegue exige ambos y ejecuta la recuperación de imagen si falla el específico. `Start-ToritoCloudLab --check` usa ahora health específico.

Evidencia: 255 tests C#, 40 requests concurrentes con dos configuraciones sin conexión SQL, pruebas de discriminador/cookies y handler HTTP, arranque legado Development con validación de dependencias y conexión ficticia sin abrir. HTTP Linux: login/catálogo/fiscal en raíz y ruta explícita; cookies y logout, rechazo de manipulación/reenvío entre rutas, empresa distinta/terminal inválido y scopes Centro/Norte; 12 health concurrentes. Los otros 17 contenedores siguen iguales. Sin inspección de UI, ventas, emisiones ni llamadas de proveedores.

Release al cerrar ese incremento: `carnicerias/saas-api:6a64df4f2a81`, artefacto `release-20261210-05.tar.gz`, SHA-256 `6a64df4f2a81d468c84b5362ac54fb957c508840a1ab2bce72ef92d8b49d52ef`. Respaldo previo `backups/torito-20261210T161313Z.dump` y claves privadas, índice verificado; restauración real/automatización pendientes. Evidencia `routing-http-verification.json`. Repetir en Linux: `python3 verify-routing-http.py`. Ver [contrato, pruebas y límites R1](../../tasks/saas-enrutamiento-todo.md).

**R2 pendiente:** prueba real con dos bases, separación física del control plane, provisión de nuevos tenants/secretos, selector del portal, instalador, métricas, balanceador y coordinación distribuida. No se creó otra empresa/base. Control y Torito comparten físicamente la única base autorizada; su caída afecta al directorio. El enrutamiento implementado permite resolver recursos distintos, pero no demuestra aislamiento real entre dos bases aún.

Referencias del diseño: [EF Core multitenancy y duración del contexto](https://learn.microsoft.com/en-us/ef/core/miscellaneous/multitenancy), [Data Protection y aislamiento de aplicaciones](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-10.0). No se agregaron paquetes ni se recompilaron binarios nativos/portal compartidos con la demo.


## Superadmin, provisión y micrositios — estado actual 10/12/2026

| Acceso | Uso | Credenciales privadas en Windows |
| --- | --- | --- |
| [Superadmin](https://10.10.0.7:18444/superadmin) | Alta de empresas y consulta de su estructura | .local-backups/clouddev/.secrets/acceso-superadmin-saas.txt |
| [Torito](https://10.10.0.7:18444/empresas/TORITO/) | Administración propia de Torito | acceso-torito.txt en la misma carpeta |
| [PILOTO](https://10.10.0.7:18444/empresas/PILOTO/) | Empresa ficticia de prueba, administración propia | acceso-piloto-saas.txt en la misma carpeta |

Cada nueva empresa nace sin sucursales/cajas, productos ni integraciones heredadas. Su administrador crea la primera sucursal al ingresar y las restantes/cajas en Organización. PILOTO ya tiene Centro y Norte, una Caja 1 en cada una, creadas durante la prueba con su administrador. Su contraseña actual se conserva en el archivo privado; no usar la inicial de la solicitud. No se emitieron ventas ni comprobantes para validar.

API y Bootstrap activos: 59b08f8b2064. Paquete release-20261210-08.tar.gz, SHA-256 59b08f8b20646c83490d979795745f41141e3fba6a539ab010434d06f9f795ce. Artefactos nativos de Torito y perfiles congelados conservados. Sin reiniciar/cerrar la ventana del usuario.

### Recursos y permisos nuevos

- El directorio central sigue en carnicerias_saas_dev. Control privado en saas_operator; la API comercial no puede leerlo. ControlAPI usa carnicerias_saas_control_api sin DDL ni acceso comercial; worker usa carnicerias_saas_provisioner con CREATEDB/CREATEROLE, NOINHERIT y sin superusuario. Preparación rechaza membresías ajenas antes de conceder permisos.
- Nueva base carnicerias_t_UUID, roles ct_UUID_owner/app y marcador de propiedad por tenant. CREATE DATABASE inicialmente ALLOW_CONNECTIONS false, después ACL privadas y habilitación. No se aceptan nombres SQL desde formularios, no se reutilizan bases con objetos ajenos y no hay DROP/reset automático.
- Secretos inmutables bajo .secrets/provisioner-tenants/UUID, manifiestos dinámicos .secrets/tenant-resources/UUID.json, claves .secrets/tenant-keys/UUID. Directorios 0700; contraseñas/DSN privadas. API monta recursos sólo lectura y keyrings para su operación. Nuevos tenants publicados sin reiniciar la API.
- El worker es un servicio separado, sin socket Docker ni credenciales owner del control, con límites de recursos. Su healthcheck ejecuta probe-saas-provisioner: heartbeat reciente, directorios esperados, consulta real de cola y permisos mínimos. El heartbeat de lote tiene el límite de cinco minutos descrito en la arquitectura; carga masiva no ensayada.
- prepare-saas-control.py crea esquema/cuenta inicial sólo si faltan; no restablece passwords. Deploys existentes verifican Torito con show-cloud-tenant sin volver a sembrar su organización. Mantienen el sobre cifrado inicial. La rotación de integraciones continúa siendo una operación separada.

### Despliegue y recuperación

Transferir también compose.application.yaml, deploy-application.py y prepare-saas-control.py versionados. El despliegue configura las nuevas rutas y recursos, exige readiness Torito, HTML de micrositio y worker saludable/probe antes de aceptar. Si falla tras actualizar imágenes, restaura la imagen anterior de API; conserva el worker anterior si aún no comenzó su actualización, o restaura su imagen y contrato de healthcheck anterior si ya fue reemplazado. Revisión estática y cinco pruebas del handler real con CLI simulada, incluyendo worker previo sin sonda o con NONE; no se provocó caída de la instancia en uso. No revierte migraciones ni restaura un backup antiguo automáticamente.

CARNICERIAS_LAB_START_PROVISIONER=false detiene y verifica detenido el worker normal antes de las pruebas exclusivas de interrupción/recuperación. En operación normal omitir esa variable: el worker procesa altas pendientes. No ejecutar recover contra el worker normal activo ni repetir esas mutaciones después de la validación inicial.

### Evidencia y verificación

276 tests C#, 366 web, ESLint de archivos modificados, build web y publicaciones Linux aprobados. Se corrigió el reemplazo del base href minificado y se añadió regresión; los micrositios cargan HTML/assets por HTTP. La prueba de POS ahora exige ocultar el ID interno y conservar Ticket interno no fiscal, según el comportamiento solicitado. Warnings existentes de presupuestos CSS/CommonJS no bloqueantes; sin nuevas dependencias.

Pruebas reales Torito/PILOTO: reserva e idempotencia concurrentes, conflictos antes de DDL, dos workers/un trabajo, interrupción con base cerrada y recuperación conservando OID/secretos, rechazo de adopción de objetos, CONNECT y sesiones/credenciales cruzadas rechazados. Administrador crea 2 sucursales y 2 cajas; estructura Superadmin sin credenciales. Cambio de contraseña y organización sobreviven reanudación. Tenant no disponible devuelve 503 sin afectar al otro. No hay fallback a otra base. Regresión Torito mantiene catálogo, fiscal y scopes. Los 17 contenedores preexistentes mantienen ID/estado/inicio/reinicios.

Evidencia privada Linux: saas-superadmin-verification.json, saas-superadmin-final-verification.json y routing-http-verification.json. Esta última corresponde a regresión Torito; su campo secondDatabaseTested=false no representa la prueba separada de PILOTO. Verificación posterior no destructiva de instalación, salvo creación de nuevos respaldos al ejecutar finish:

```sh
python3 verify-saas-superadmin.py verify
python3 verify-saas-superadmin.py finish
python3 verify-routing-http.py
python3 test-deploy-recovery.py
```

verify reconoce la validación inicial persistida y comprueba health; las pruebas mutables completas de enqueue/recover/verify se ejecutaron durante el alta inicial autorizada. No son una batería para ejecutar en una base productiva. Aceptación visual del portal y periféricos pendiente del usuario; no se inspeccionaron ventanas.

Respaldos finales: backups/torito-20261210T174535Z.dump, backups/piloto-20261210T174535Z.dump y backups/saas-keys-20261210T174535Z.tar.gz, archivos privados con TOC verificado. Restauración real, automatización, roles globales y copia externa requieren un procedimiento ensayado; no se afirma recuperabilidad productiva.

Contrato detallado y límites: [Superadmin y micrositios](../../documentacion/arquitectura/superadmin-saas-y-micrositios.md). Main/origin/main se conservan en 6693dfd para la demo; estas capacidades pertenecen a la feature.


## Cliente e instalador — actualización vigente 11/12/2026

Instalador completo Windows x64 0.2.0 disponible. Inicia configuración del servidor y canje de código de activación por caja. Administrador emite desde Organización del micrositio; no pide guardar credenciales técnicas al crear una caja SaaS. Esquema aditivo terminal_activations en ambas bases y en altas nuevas, con barrido previo y posterior al reemplazo del worker. Main y sus servicios de demo se conservan.

Release Linux actual: carnicerias/saas-api:5feb0532d416 y Bootstrap del mismo tag. Archivo release-20261211-04.tar.gz, SHA-256 5feb0532d4160f3af3c8393df237d038084c99bb648e1a9ceab522da7a892c3b. Esquema EF no cambió; no se migró Windows. 282 tests C#, 161 nativos y 368 web; ESLint/builds y revisión independiente sin bloqueantes. Instalación/desinstalación silenciosas, módulos del runtime, Electron/DPAPI con respuesta perdida y reinicio, sesiones/contexto/periféricos verificados. HTTP/SQL probó expiración, consumo único/reintento, rechazo entre empresas y concurrencia con rotación/apertura/login. Caja Instalador adicional en PILOTO, usuario de alcance sucursal de prueba inactivo; cero ventas/emisiones, apertura de prueba cerrada con saldo cero.

Regresión Torito mantiene scopes/cookies/catálogo/fiscal; 17 contenedores ajenos sin cambios. Respaldos posteriores: torito-20261211T114813Z.dump, piloto-20261211T114813Z.dump y saas-keys-20261211T114813Z.tar.gz en backups, TOC verificado. Restauración/automatización/copia externa pendientes.

El paquete Windows está en .local-backups/clouddev/installer-20261211-03/Carnicerias-POS-SaaS-0.2.0-Setup.exe, SHA-256 fb8658c396e6f9155eba3f3578c7dbb6622e9d3ee30ab269459f2c06fb32af00; no contiene credenciales. Paquete de laboratorio sin firma comercial, con huella pública precargada para este servidor. Guía, comandos y límites: [instalador y activación](../../documentacion/despliegue/pos-saas-instalador-activacion.md). Offline, actualizaciones automáticas y aceptación en otra PC física siguen pendientes.

## Estado vigente tras la demo — 16/12/2026

API y worker reactivados y luego actualizados a 416c31b9872b; DB existente conservada. Release release-20261216-01.tar.gz, SHA-256 416c31b9872b27acff8315bb7e1afd7eb85d64fdefa5c55d20dade018717ab16. Superadmin, Torito y PILOTO siguen en las direcciones anteriores. Las referencias de imágenes y paquetes de los cortes anteriores son históricas. No se tocaron los servicios/base/perfiles main de Windows.

Instalador vigente: RI-POS-SaaS-0.2.1-Setup.exe, .local-backups/clouddev/installer-20261216-01 en la raíz Windows, SHA-256 2fe341a5dc90813ee200088177603f7fe07498751705276544d5d97b4aa9b468. Incluye las mejoras de demo ya copiadas a feature. [Guía actual](../../documentacion/despliegue/pos-saas-instalador-activacion.md).

Respaldo previo de ambas bases y claves: sufijo 20261216T120137Z en backups; índices verificados, sin restaurar ni crear bases. Evidencia del host: resume-preflight-20261216.json y resume-routing-verification-20261216.json. Regresión HTTP: catálogo122, dos cajas/sucursales, cookies, tenant desconocido/manipulado rechazado; 17 contenedores ajenos conservados. No se realizaron ventas, emisiones ni llamadas a proveedores. API/worker deben estar healthy al cerrar.

El instalador pasó instalación/desinstalación y módulos nativos. 291C#,164nativas,383web correctas, compilaciones Linux/web/nativa correctas. Se reutilizaron dependencias de main sólo para lectura mediante junctions del worktree; salidas de build separadas. Sigue pendiente actualizar dependencias aisladas, firma comercial, aceptación en otra PC y continuidad offline.


## Continuidad offline V1 — corte posterior del 16/12/2026

Estado vigente: API y Bootstrap00aa31bcc4a8, release-20261216-02.tar.gz, SHA-25600aa31bcc4a8dc9e9183e1edb41a82cba22f2021358adefbcff519cf3f8bdaeb. Sin migración nueva. OfflineSales habilitado en SaaS,8horas y tope ARS1.000.000. Paquete Windows0.3.0 en installer-20261216-02; los cortes anteriores son históricos.

Respaldos previos de ambas bases y claves sufijo20261216T132435Z; TOC comprobado, restauración pendiente. Verificación final: Torito/PILOTO ready, micrositios/iconos correctos, API/worker healthy y17contenedores ajenos iguales. Prueba aprobada creó dos ventas ficticias en una caja exclusiva de Torito; efectivo/stock una vez, apertura cerrada y cajero inactivo. Sin llamadas a proveedores. Evidencia: offline-before-20261216.json, offline-preflight-20261216.json, offline-sales-verification-20261216.json y offline-final-verification-20261216.json.

298C#,178nativas,387web aprobadas. Prueba Electron/DPAPI sin ventanas con caída simulada por cliente, reinicio y acuse perdido. Límites, incidencia corregida del harness y pendientes en [continuidad](../../documentacion/producto/continuidad-offline-saas.md). Scripts mutables verify-offline-sales.py requieren autorización específica; no ejecutar prepare/finish contra datos reales ni repetir sobre la prueba ya finalizada. No mostrar ni versionar sus archivos privados de credenciales.


## Clover físico — corte posterior 16/12/2026

API y Bootstrap actuales f470414e9b58, release-20261216-05.tar.gz, SHA-256 f470414e9b584d5544e7e543fe9e9839813b53bb09798747016f97bf2c2f6fa5. Cliente Windows distribuido sigue0.3.0. Origen OAuth Clover configurado para callback canónico de Torito y relay temporal local por el túnel existente; no se publica la API de negocio. App Secret guardado cifrado, autorización nueva pendiente del usuario; no se reutilizaron tokens Windows ni se iniciaron pagos.

Respaldo previo dos bases/claves195245Z con TOC; API/worker healthy y17contenedores ajenos iguales. 320C#,3pruebas relay y smoke HTTPS público correctos. Recuperados bloqueos por conteo rígido de cajas y handler SaaS faltante. No confundir esta puesta en marcha OAuth con cobro Clover finalizado. [Guía y evidencia](../../documentacion/despliegue/clover-flex-4-sandbox.md).
