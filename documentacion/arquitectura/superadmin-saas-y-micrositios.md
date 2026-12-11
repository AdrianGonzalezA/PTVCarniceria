# Superadmin SaaS y micrositios de administración

Fecha: 10/12/2026. Rama: feature/ArquitecturaNubeSASS. Implementado y desplegado en laboratorio Linux; aceptación visual pendiente del usuario. Main/demo conservadas.

## Accesos y responsabilidades

| Acceso | Responsable | Alcance |
| --- | --- | --- |
| /superadmin | Operador del SaaS | Crear empresas, consultar estados, reintentar altas fallidas y consultar sucursales/cajas. |
| /empresas/CODIGO/ | Administrador de esa empresa | Identidad visual propia, usuarios, configuración, sucursales y cajas de su empresa. |
| /tenants/CODIGO/api | API de esa empresa | Sesiones, permisos y operaciones contra su base; la ruta no acredita autorización. |

Un tenant equivale a una empresa y un CUIT, con varias sucursales. El alta pide nombre, código, CUIT y usuario/correo/contraseña del administrador inicial. La empresa nace sin sucursales ni cajas: en el primer acceso su administrador crea la primera sucursal; luego utiliza Organización para las restantes y las cajas. Superadmin consulta esa estructura sin editarla ni recibir credenciales de terminal.

La dirección del micrositio fija el código de empresa, su navegación y el destino de sus peticiones y descargas. Se reutiliza una aplicación Angular común con identidad y datos separados; no se duplica el código por cliente. Torito conserva también su alias raíz para las cajas existentes. El micrositio no admite contenido JavaScript/HTML arbitrario subido por clientes.

## Alta durable y recuperación

1. La API valida y reserva código/CUIT con un RequestId. Guarda un hash Argon2 del password, nunca la contraseña en claro. Dos solicitudes idénticas convergen en el mismo trabajo; reutilizar el identificador con otro contenido devuelve conflicto.
2. Un worker separado toma un bloqueo de sesión por trabajo. Sólo admite nombres de bases y roles derivados del UUID generado en el servidor.
3. Crea roles marcados y una base inicialmente cerrada a conexiones. Aplica acceso privado y comprueba propiedad antes de habilitarla; no adopta una base con objetos ajenos.
4. Migra esa base y crea empresa, administrador, permisos, lista Mostrador e IVA 21/10,5. Sin productos, sucursales, ventas ni integraciones de otra empresa.
5. Publica conexión runtime y claves propias en archivos privados; valida la instalación y registra el directorio central al final. Sólo entonces muestra Lista.

Los estados son pendiente, en preparación, lista o fallida; la indisponibilidad técnica del directorio prevalece sobre el éxito histórico del trabajo. Un fallo conserva sus recursos. El reintento usa el mismo UUID/base y verifica identidad; no borra bases ni vuelve a establecer la contraseña que el administrador ya haya cambiado. No hay transacción distribuida entre PostgreSQL y archivos: la recuperación es por etapas verificables.

## Separación de accesos

- Superadmin tiene sesión/cookie propia, fuera de /api comercial, con HttpOnly/Secure/SameSite Strict y control de origen. Una sesión empresarial no autoriza operar la plataforma.
- La API de control no puede crear bases/roles ni leer tablas comerciales. El runtime de empresa no puede leer hashes/sesiones de operador ni ejecutar DDL.
- El worker usa un rol exclusivo CREATEDB/CREATEROLE, sin superusuario, con membresías limitadas a roles de tenants que poseen el marcador esperado. Es un componente privilegiado de laboratorio, no una frontera equivalente a un clúster por cliente. No tiene socket Docker.
- Cada nueva empresa tiene base, propietario/runtime y keyring propios; PUBLIC no tiene CONNECT. Cookies explícitas y cifrado se ligan al tenant. Recursos dinámicos se aceptan sólo desde manifiestos privados del servidor y nombres derivados del UUID.
- La aplicación comprueba identidad central/local, CUIT, referencias, esquema y actividad antes de permitir acceso. No cambia de base por un header o un campo del formulario.

## Micrositios y dominios futuros

La primera etapa utiliza /empresas/CODIGO/ bajo el HTTPS de laboratorio. Un dominio o subdominio propio será un alias registrado y verificado por el operador hacia el mismo TenantId. Requerirá DNS, certificado TLS, proxy, allowlist de Host, canonicalización, cookies/origen y callbacks de proveedores revisados. No resolver empresas directamente desde cualquier Host recibido ni permitir dominios arbitrarios desde un login. Ese aprovisionamiento todavía no está implementado.

## Evidencia y límites

276 pruebas C#, 366 pruebas web, build Angular y publicaciones Linux correctas. HTTP/SQL sobre Torito y Empresa Piloto SaaS verificaron sesiones y credenciales cruzadas rechazadas, CONNECT entre bases denegado, idempotencia concurrente, interrupción después de CREATE DATABASE, rechazo de adopción con objetos, dos workers sobre un trabajo y reanudación sin perder contraseña/sucursales. PILOTO quedó con Centro y Norte y una Caja 1 en cada sucursal, creadas con su administrador; cero ventas de validación. Torito conserva 122 productos y sus configuraciones. Se probaron HTML/assets de los micrositios por HTTP, sin inspeccionar ventanas del usuario.

Control y Torito aún comparten físicamente carnicerias_saas_dev; su caída afecta al directorio. No hay balanceador/réplicas, journal offline, instalador de alta automática, dominios propios, facturación SaaS ni soporte remoto completo. Las nuevas empresas no heredan los certificados o cuentas de Torito: deben configurarse y habilitarse explícitamente. Clover enrutado sigue bloqueado por callback global; Mercado Pago requiere vinculación y webhook canónicos por tenant.

El worker tiene healthcheck con heartbeat y acceso real a la cola/permisos. Un lote que tarde más de cinco minutos sin renovar heartbeat puede quedar unhealthy; no se probó carga masiva. Se debe medir y ajustar el seguimiento de progreso antes de escalar. El rollback de imágenes y su compatibilidad con un worker anterior fueron revisados estáticamente y cubiertos por cinco pruebas de orquestación con CLI simulada (con/sin sonda, fallo anterior a worker y reinicios); no se inyectaron caídas del servicio en uso. Los respaldos de ambas bases y claves tienen índice verificado, pero no hay restauración real ensayada, automatización ni copia externa.

Ver [operación y accesos privados](../../deploy/cloud-dev/README.md), [checklist](../../tasks/saas-superadmin-todo.md) y [roadmap completo](roadmap-saas-nube-y-continuidad.md).

Referencias técnicas: [PostgreSQL CREATE DATABASE](https://www.postgresql.org/docs/18/sql-createdatabase.html), [atributos de roles](https://www.postgresql.org/docs/18/role-attributes.html), [bloqueos](https://www.postgresql.org/docs/18/explicit-locking.html), [interceptores Angular](https://angular.dev/guide/http/interceptors).


## Actualización 11/12: provisión del cliente

Ya existe instalador Windows completo y activación desde Organización para cualquier empresa SaaS. Reemplaza el pendiente de instalador básico indicado en el corte anterior; actualización automática y offline permanecen pendientes. Ver [guía de instalación](../despliegue/pos-saas-instalador-activacion.md).
