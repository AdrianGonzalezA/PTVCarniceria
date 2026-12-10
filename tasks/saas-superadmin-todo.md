# SuperAdmin SaaS y micrositios por empresa

10/12/2026. Solicitud explícita: alta de empresas con base independiente en feature/ArquitecturaNubeSASS sin afectar main/demo 11/12. Aclaraciones: cada administrador crea sus sucursales y cajas; SuperAdmin puede consultarlas. Cada empresa tiene micrositio de administración.

## Contrato

- Portal SuperAdmin con autenticación propia de control; no utiliza sesiones empresariales ni otorga permisos de fabricante a usuarios de clientes.
- Alta: CUIT único, nombre, código canónico, administrador inicial usuario/correo/contraseña. Solicitud duradera e idempotente, con estado/errores consultables y reintento sobre el mismo trabajo. Nunca guardar contraseña inicial en claro en la cola ni devolver hashes/credenciales SQL.
- Worker independiente con permisos DDL acotados al PostgreSQL SaaS Linux; API sin CREATEDB/CREATEROLE, Docker socket ni claves owner. Nombres de base/roles generados desde TenantId, nunca entrada libre. Sin clonación de históricos, integraciones o certificados de otra empresa.
- Creación por etapas verificables: roles/base con propiedad marcada, migraciones, empresa/administrador/permisos sin sucursales/cajas, configuración fiscal inicial sin emisión, credencial runtime y keyring propios, registro local/central y publicación del recurso. No borrar/reiniciar bases al fallar. Reintento verifica identidad y conserva datos.
- Publicación dinámica de recursos permite usar el tenant sin reiniciar las cajas existentes. Integraciones nuevas apagadas hasta configurar y verificar.
- Micrositio inicial `/empresas/CODIGO/`, base de navegación propia y API `/tenants/CODIGO/api`; no cambia de empresa por campos/headers. Preparado para futuros dominios propios, que no se aprovisionan automáticamente hoy.
- Primer acceso de administrador sin sucursales permite crear su primera sucursal sin simular un contexto operativo. Después usa administración existente para sucursales/cajas. SuperAdmin ve estructura en modo consulta.
- UI respeta diseño existente, idioma es-AR y errores legibles. Estado de provisión explícito, sin éxito anticipado.

## Ejecución

- [x] S1 Contratos/modelo/SQL de control y pruebas.
- [x] S2 Autenticación y API de SuperAdmin; enqueue/listado/estructura/reintento.
- [x] S3 Worker idempotente, recursos dinámicos y permisos separados.
- [x] S4 Micrositios, primer acceso sin sucursales y portal web.
- [x] S5 Build/pruebas/entorno Linux con una empresa ficticia nueva persistente y aislamiento real; regresión Torito y main protegida.
- [x] S6 Documentación, accesos privados, horas y publicación de feature.

## Riesgos y verificación

No elevar rol comercial, no aceptar nombres SQL/rutas desde HTTP, no filtrar hashes ni contraseñas, no doble alta por reintento, no marcar listo antes de migración/recursos, no copiar certificados/MP a una nueva empresa ni usar callback de otro tenant. Bloqueo de trabajo entre procesos y recuperación sin DROP. Pruebas HTTP/SQL/componentes sin abrir ni inspeccionar ventanas; aceptación visual corresponde al usuario. Mantener recursos/artefactos separados de demo.


## Resultado

Release08 desplegada con worker saludable. 276 pruebas C# y 366 web; ESLint de archivos cambiados, build web y publicaciones Linux correctos. Torito/PILOTO en bases independientes, dos sucursales y dos cajas PILOTO creadas por administrador, Superadmin sólo consulta; idempotencia y recuperación sin DROP verificadas. Regresión Torito y sus perfiles correctos, 17 contenedores preexistentes sin cambios. Respaldos de ambas bases y claves con índice verificado; restauración/automatización pendientes. Ver runbook para evidencia y accesos privados. Validación visual queda al usuario.
