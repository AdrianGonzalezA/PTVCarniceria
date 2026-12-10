# Directorio de tenants SaaS — ejecución del backlog

Fecha: 10/12/2026. Rama: feature/ArquitecturaNubeSASS.
Fuente aprobada: [roadmap SaaS](../documentacion/arquitectura/roadmap-saas-nube-y-continuidad.md), D01/D07–D09 y continuación autorizada del desarrollo.

## Objetivo de este incremento

Registrar la instalación existente de Torito en un directorio persistente y comprobar su identidad desde la API. Es la primera parte del directorio/enrutamiento del roadmap. El cambio no convierte aún el arranque dedicado en un router multiempresa.

Durante el laboratorio, los metadatos de control residen en saas_control dentro de carnicerias_saas_dev, única base cloud autorizada. La separación física del control plane y las pruebas reales con una segunda base quedan para su autorización específica.

## Contrato del directorio

- TenantId, CompanyId y código de empresa son identidades distintas y explícitas; el vínculo existente debe coincidir.
- Nombre comercial y CUIT emisor se toman de la empresa/configuración fiscal guardadas. No se usa el CUIL representado para el padrón.
- Se guardan referencias lógicas a conexión/claves, nunca contraseñas, cadenas de conexión, certificados ni rutas privadas.
- Unicidad de tenant, empresa, código, CUIT y referencias. Las referencias deben resolverse contra recursos autorizados del servidor en el futuro router.
- Versión del esquema, revisión monotónica y fechas UTC permiten comprobar compatibilidad y cambios.
- El registro se hace desde herramienta de operación con rol owner; runtime sólo puede leer.
- Repetir el mismo registro no cambia revisión/fechas. Un vínculo distinto se rechaza. Sólo nombre/versión del esquema verificados pueden actualizarse sin sustituir identidad o recursos.
- Actividad corresponde al estado técnico del registro verificado; no implementa políticas de suscripción.
- Administración de empresa puede consultar sólo su identidad pública. No hay listado global ni altas de otras empresas desde una sesión comercial.
- Una ruta o header con un tenant arbitrario nunca será prueba de autorización. El router posterior debe vincular credencial autenticada, tenant, empresa y caja antes de acceder a datos.

## Orden de ejecución y aceptación

- [x] D1 — Modelo y política de vínculo. 19 pruebas unitarias aprobadas; reintento idéntico estable y cambio de identidad rechazado.
  - Aceptar referencias lógicas y datos válidos; rechazar IDs/códigos/referencias inválidos.
  - Pruebas unitarias primero, sin bases nuevas.
  - Archivos: PlatformAccess/TenantDirectoryEntry.cs; prueba de arquitectura.
- [x] D2 — Persistencia y registro de la instalación existente.
  - SQL versionado y registro con bloqueo/transacción; propietario escribe, app sólo lee.
  - Reintento idéntico estable; conflicto de identidad sin sobrescritura.
  - Herramienta limitada al Linux/base autorizados; ninguna migración Windows.
- [x] D3 — Consulta propia y comprobación de la API.
  - Endpoint administrativo propio con permiso de organización.
  - DTO sin secretos/referencias de infraestructura.
  - Guard opcional habilitado sólo después de registrar Torito; estado/vínculo inválido devuelve servicio no disponible.
- [x] D4 — Integración, despliegue y regresión.
  - Verificar metadata, reintento, rechazo de escritura con rol runtime y consulta admin/cajero.
  - Compilar y desplegar sólo Linux; mantener interfaz/sesiones de Torito y demo main.
  - Actualizar documentación y registro de horas; publicar en feature.
- [x] R1 — Enrutamiento autenticado de la API compartida.
  - Contrato de selección previo al login y prueba de ruta ligada a la sesión/credencial de terminal.
  - Contexto de conexión y Data Protection por tenant; no usar headers como autorización.
  - Compatibilidad de los perfiles de Torito y fallos aislados por tenant.
- [ ] R2 — Segundo tenant y réplicas.
  - Probar dos bases/tenants con alcance autorizado, balanceador y coordinación compartida.
  - No crear una segunda base como consecuencia implícita de este checklist.

## Verificación

Usar las salidas independientes bajo .local-backups/clouddev.

```text
dotnet test tests/Carnicerias.ArchitectureTests/Carnicerias.ArchitectureTests.csproj --artifacts-path .local-backups/clouddev/artifacts --verbosity quiet
dotnet publish src/Carnicerias.Api/Carnicerias.Api.csproj -c Release -r linux-x64 --self-contained false --artifacts-path .local-backups/clouddev/api-artifacts -o .local-backups/clouddev/publish-api --verbosity quiet
```

Pruebas HTTP/SQL sólo sobre Torito y datos de control propios. Sin ventas, cobros, emisiones ni inspección de ventanas. El usuario realiza la aceptación visual.

## Resultado del 10/12/2026

223 pruebas C# aprobadas y publicaciones Linux correctas. Torito registrado en revisión 1; reintento estable, identidad en conflicto rechazada y DML de control denegado al runtime. HTTPS confirma DTO propio, 403 al cajero y 409 al cambiar CUIT, sin modificar el emisor guardado. Se compara esquema registrado, aplicado y compilado, CUIT, empresa activa y vínculo persistente. El guard cubre API y OAuth Clover; el endpoint administrativo permite diagnosticar disponibilidad efectiva. Sin llamadas a proveedores ni operaciones comerciales de validación. Los 17 contenedores anteriores siguen sin cambios.

El primer intento detectó FormatException por llaves de regex al ejecutar el DDL con formateo de EF; se corrigió con DbCommand literal antes de reemplazar la API. Release válida: 5f634ef818b3. La recuperación de imagen ante fallo/timeout se revisó estáticamente; no se provocó una caída del servicio para comprobarla. Detalle y verificación repetible en el runbook del laboratorio. R1 se completó después en el [incremento de enrutamiento](saas-enrutamiento-todo.md); R2 sigue abierto.

Actualización R1: API con rutas de tenant, conexión/claves por request y cookies ligadas a tenant desplegada el 10/12. Ver checklist específico. Pruebas reales con un segundo tenant/base y réplicas siguen pendientes; no se crean bases adicionales implícitamente.


## Actualización posterior: Superadmin y segundo tenant

Los límites anteriores describen el cierre de este incremento. El 10/12 se autorizó y verificó PILOTO con base independiente, alta durable desde Superadmin, micrositio propio y dos sucursales/cajas creadas por su administrador. Aislamiento real de sesiones/credenciales/CONNECT y recuperación comprobados. Ver [S1–S6](saas-superadmin-todo.md). R2 sigue abierto sólo para réplicas/balanceador, separación física del control y coordinación distribuida; offline e instalador permanecen en roadmap.
