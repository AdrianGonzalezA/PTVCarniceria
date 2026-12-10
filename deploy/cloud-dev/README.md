# Laboratorio SaaS — Carnicerías Torito

Actualizado: **10/12/2026**. Rama: `feature/ArquitecturaNubeSASS`. Torito online y enrutamiento de API por empresa operativos; un solo tenant/base real autorizado. No es una versión productiva.

## Estado disponible para probar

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
| Contenedores | `carnicerias-saas-dev-db`, `carnicerias-saas-dev-api` |
| Base / volumen | `carnicerias_saas_dev` / `carnicerias-saas-dev-pgdata` |
| Red | `carnicerias-saas-dev-net`, bridge propio |
| SQL | Sólo loopback Linux `127.0.0.1:55434`; por túnel SSH desde otro equipo |
| PostgreSQL | 18.7 bookworm, digest fijado en Compose; montaje v18 en `/var/lib/postgresql` |
| Roles SQL | Owner para migraciones y `carnicerias_saas_app` para ejecución, sin superusuario, crear bases ni roles; runtime sin DDL y sólo lectura sobre el vínculo tenant/empresa |
| Recursos | DB 512 MiB/0,5 CPU; API 512 MiB/0,5 CPU; sin swap adicional |
| API | Usuario 1000, filesystem de sólo lectura, sin capabilities, no-new-privileges, temporales limitados |
| Claves | `.secrets/data-protection`, persistentes por tenant; tickets ARCA cifrados en `/keys/wsaa-tickets` |
| Credenciales SQL/TLS | Archivos privados del servidor; no variables de entorno con contraseñas ni valores en Compose |
| Artefacto desplegado | `9ff7d365cfe27c0c1fe67620a0b44ca61a0f1b3c9b2a630f923fe735b8174ee3` |
| Imagen API | `carnicerias/saas-api:9ff7d365cfe2` |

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

Pendiente: alta y validación real de un segundo tenant/base, selector multiempresa del portal, réplicas/balanceador con coordinación distribuida, alta de tenants por operador, instalador de caja, journal offline/sincronización, contingencia fiscal, observabilidad y soporte remoto. Esta instancia dedicada de Torito es un puente para verificar Linux y la operación online. Ver [roadmap](../../documentacion/arquitectura/roadmap-saas-nube-y-continuidad.md).

## Historial

- 10/12, infraestructura inicial: b2c2b9b creó una base vacía aislada con credenciales/recursos propios.
- 10/12, primer despliegue online: se aprovisionó Torito, copiaron catálogos autorizados y trasladaron integraciones cifradas; se prepararon perfiles separados y verificaciones sin ventanas. Se actualiza este documento para que no confunda el estado inicial vacío con el actual.

Referencias: [PostgreSQL oficial](https://hub.docker.com/_/postgres), [secretos Compose](https://docs.docker.com/compose/how-tos/use-secrets/), [Data Protection](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-10.0), [verificación de certificados Electron](https://www.electronjs.org/docs/latest/api/session#sessetcertificateverifyprocproc).

## Corrección de arranque — 10/12/2026

El nombre acentuado de la aplicación generaba un User-Agent que Electron convertía a U+FFFD al construir encabezados de peticiones secundarias del protocolo app. El documento inicial podía cargar, pero el módulo JavaScript fallaba con ByteString y dejaba la caja en blanco. Se normaliza únicamente el encabezado a ASCII antes de crear la ventana; no se cambia el nombre visible, credenciales ni perfiles.

Se reprodujo el fallo exacto en Chromium sin ventana, cargando documento, módulo y fetch a API simulada. La prueba versionada protocol-user-agent-smoke.cjs falla con --raw-agent y pasa aplicando la normalización; no inspecciona DOM ni ventanas del usuario. 152 pruebas nativas y compilación aprobadas. Se actualizó sólo la salida nativa Torito y se volvió a iniciar Centro después de que el usuario cerró la ventana blanca. Aceptación visual a cargo del usuario. Main y los servicios de la demo se conservan.

## Directorio persistente — 10/12/2026

Torito tiene un registro en `saas_control.tenant_directory`, dentro de la única base Linux autorizada. Identifica tenant, empresa, código, nombre y CUIT emisor; contiene referencias lógicas a recursos, versión de esquema, estado técnico, revisión y fechas. No almacena conexiones, claves ni certificados. El CUIT queda ligado a esta identidad; cambiarlo desde configuración fiscal devuelve 409 sin guardar. No define políticas comerciales de suscripción.

El despliegue ejecuta `register-cloud-tenant /private/installation.json` con el propietario, después verifica permisos y habilita `CloudTenant__DirectoryEnabled=true`. Repetir datos idénticos conserva revisión y fechas; no sustituye identidad/recursos ni reactiva un registro no disponible. El rol runtime sólo lee directorio, vínculo e historial de migraciones; no escribe metadatos de control.

La API compara estado, referencias esperadas, empresa activa, vínculo, CUIT y migración registrada/aplicada/compilada antes de atender rutas de datos, incluidas las rutas OAuth Clover. Inconsistencia devuelve 503 y readiness falla. Administración puede consultar sólo su registro mediante `GET /api/admin/cloud-tenant`, con permiso OrganizationManage; muestra identidad pública y disponibilidad efectiva, sin CUIT, referencias ni secretos. El cajero recibe 403. No existe listado global ni provisión HTTP.

**Estado histórico al cerrar D1–D4:** la API seguía dedicada a Torito. La actualización R1 siguiente incorpora selección por ruta y autenticación por tenant; no basta con enviar un header de empresa.

Evidencia: 223 pruebas C#, publicación API/Bootstrap Linux, registro/reintento y rechazo de conflicto, lectura runtime de esquema/directorio y denegación de INSERT/UPDATE/DELETE, admin/cajeros, rechazo de cambio CUIT, catálogo de 122 productos/siete categorías y aislamiento entre sucursales. Sin llamadas externas ni ventas/emisiones/reintegros de validación. Los 17 contenedores anteriores mantienen identidad, estado, inicio y reinicios. La caja abierta no se cerró ni se relanzó.

Release activa: `carnicerias/saas-api:5f634ef818b3`; artefacto `release-20261210-04.tar.gz`, SHA-256 `5f634ef818b3e66c6981616bd8d82409f202f83cd2dedcce230ee9845debf375`. Certificado, claves y credenciales se conservaron. Respaldo previo: `backups/torito-20261210T153804Z.dump`, índice verificado y paquete privado de claves; restauración real/automatización pendientes. Evidencia adicional del host: `directory-sql-verification.json` y `directory-http-verification.json`.

Verificación repetible, sólo en el Linux y entorno autorizados:

```sh
python3 verify-directory-sql.py
python3 verify-directory-http.py
```

Estos scripts usan archivos privados existentes sin imprimir credenciales; prueban metadatos de control y sesiones de comprobación, sin emitir/cobrar. La prueba SQL de conflicto usa un manifiesto temporal inválido, verifica rechazo y lo elimina; no crea otro tenant ni base.

La primera ejecución falló antes de sustituir la API: EF interpretaba llaves de regex del DDL como formato compuesto. La herramienta ahora envía ese recurso estático mediante DbCommand literal; los valores variables siguen parametrizados. Se repitió el despliegue con éxito. La recuperación restaura la imagen anterior si la validación o arranque falla o agota su tiempo; se revisó el código, sin inyectar caídas en la instancia usada por el usuario. Ver [checklist del incremento](../../tasks/saas-directorio-tenants-todo.md).

## Enrutamiento de API R1 — 10/12/2026

Ruta canónica: `/tenants/TORITO/api/...`. La API valida código, busca el registro central con conexión de control independiente y resuelve sólo recursos de la allowlist privada `.secrets/tenant_resources`, montada como secreto. `CloudTenant__RoutingEnabled=true` y `CloudTenant__ResourcesFile=/run/secrets/tenant_resources` activan el modo. La allowlist contiene referencias y ubicaciones del servidor, sin contraseñas. Los secretos se leen al construir el router; cambios requieren despliegue/reinicio controlado. Un recurso inválido o compartido con otra empresa no recurre a otra conexión.

El DbContext es de la petición y se crea después de fijar su tenant; el contexto no admite reemplazo. Se comparan registro central, registro local, empresa, CUIT, referencias y esquema. Las sesiones y credenciales de caja se consultan en ese destino y se restringen por CompanyId. Las cookies explícitas se cifran con el proveedor del tenant y usan Path `/tenants/TORITO/api`, HttpOnly, Secure y SameSite Strict. Cerrar sesión elimina exactamente ese Path. Cambiar código en el login o enviar headers de empresa no cambia el destino.

`/api` permanece como alias fijo de Torito para el portal y cajas ya abiertas. Conserva sus cookies y perfiles. Las rutas explícitas no sirven el portal HTML: el selector multiempresa del portal y el aprovisionamiento de clientes con ruta propia siguen pendientes. La ruta no reemplaza autorización y no se usa para alojar contenido activo arbitrario de clientes en el mismo origen.

Las claves DP se reutilizan por tenant con discriminador `Carnicerias.Cloud.<TenantId>`. Los servicios ARCA enrutados pertenecen a la petición y guardan tickets/bloqueos persistentes en el keyring de su tenant; no comparten tickets entre empresas ni renuevan por perder caché en memoria. La fábrica HTTP comprueba el interruptor de integraciones del request actual, también con handlers reutilizados. No hay llamadas de fondo sin tenant autorizado.

Clover mantiene un callback global fijo en la implementación anterior y no estaba configurado: se bloquean sus rutas en modo enrutado hasta adaptar su retorno. Para Mercado Pago, cada instalación debe usar su URL de webhook con ruta canónica y su cuenta/vinculación correspondiente. No se buscan órdenes recorriendo todas las bases. Compartir una cuenta externa entre empresas requiere resolver primero la entrega de notificaciones (R2); el receptor actual confirma órdenes desconocidas sin modificar datos.

Health global `/api/health/ready` comprueba control; el campo tenant identifica el alias configurado y no garantiza salud comercial. Health específico `/tenants/TORITO/api/health/ready` comprueba identidad, esquema, empresa y acceso a integraciones. El despliegue exige ambos y ejecuta la recuperación de imagen si falla el específico. `Start-ToritoCloudLab --check` usa ahora health específico.

Evidencia: 255 tests C#, 40 requests concurrentes con dos configuraciones sin conexión SQL, pruebas de discriminador/cookies y handler HTTP, arranque legado Development con validación de dependencias y conexión ficticia sin abrir. HTTP Linux: login/catálogo/fiscal en raíz y ruta explícita; cookies y logout, rechazo de manipulación/reenvío entre rutas, empresa distinta/terminal inválido y scopes Centro/Norte; 12 health concurrentes. Los otros 17 contenedores siguen iguales. Sin inspección de UI, ventas, emisiones ni llamadas de proveedores.

Release activa: `carnicerias/saas-api:6a64df4f2a81`, artefacto `release-20261210-05.tar.gz`, SHA-256 `6a64df4f2a81d468c84b5362ac54fb957c508840a1ab2bce72ef92d8b49d52ef`. Respaldo previo `backups/torito-20261210T161313Z.dump` y claves privadas, índice verificado; restauración real/automatización pendientes. Evidencia `routing-http-verification.json`. Repetir en Linux: `python3 verify-routing-http.py`. Ver [contrato, pruebas y límites R1](../../tasks/saas-enrutamiento-todo.md).

**R2 pendiente:** prueba real con dos bases, separación física del control plane, provisión de nuevos tenants/secretos, selector del portal, instalador, métricas, balanceador y coordinación distribuida. No se creó otra empresa/base. Control y Torito comparten físicamente la única base autorizada; su caída afecta al directorio. El enrutamiento implementado permite resolver recursos distintos, pero no demuestra aislamiento real entre dos bases aún.

Referencias del diseño: [EF Core multitenancy y duración del contexto](https://learn.microsoft.com/en-us/ef/core/miscellaneous/multitenancy), [Data Protection y aislamiento de aplicaciones](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-10.0). No se agregaron paquetes ni se recompilaron binarios nativos/portal compartidos con la demo.
