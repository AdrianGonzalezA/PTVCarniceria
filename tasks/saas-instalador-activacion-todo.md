# Instalador y activación de cajas SaaS — V1

11/12/2026. Pedido autorizado: terminar cliente para cualquier empresa y entregar paquete instalable Windows, con configuración del servidor SaaS al finalizar. Feature ArquitecturaNubeSASS; main/demo intactas.

## Contrato

Windows x64, instalación por usuario sin servidor, Docker, Node ni .NET instalados por el cliente. Bundle Electron/web/serialport completo; acceso directo y desinstalación. Al finalizar abre asistente local: servidor HTTPS y código de activación; configuración/certificado de laboratorio público como valor inicial, editable. Nunca aceptar certificados inválidos silenciosamente.

Administrador de empresa genera código para una caja existente y activa, sin operaciones abiertas. Código aleatorio, prefijo empresa, 30 minutos, mostrado una vez, hash en DB. Emitir otro invalida pendientes. Reclamo atómico en base de tenant, vinculado a instalación y prueba aleatoria durable, rota credencial/revoca sesiones al confirmar; rechaza otra instalación, vencido, tenant incorrecto, caja inactiva o cambio de credencial. Reintento de la misma instalación recupera respuesta cifrada durante 24 horas si sigue vigente su credencial. No resetea datos ni permite cambiar de tenant mediante login/headers.

Cliente persiste antes del reclamo el intento cifrado con DPAPI y después la configuración/credencial cifrada atómicamente. En siguiente arranque conserva vínculo y no solicita código. API, health, periféricos, documentos y descargas siempre usan empresa aprovisionada. Perfil SaaS separado de La Rústica/Torito. Código no contiene contraseña de cajero; login/permisos existentes se conservan.

## Orden y aceptación

- [x] A1 Pruebas y cliente multiempresa sin alterar configuración legado.
- [x] A2 Tabla aditiva sólo SaaS, emisión/reclamo transaccional, UI Organización.
- [x] A3 Asistente local seguro, persistencia/reintento, empaquetado aislado.
- [x] A4 Instalador real .exe, prueba silenciosa en carpeta propia sin abrir ventanas, HTTP real en PILOTO sin ventas.
- [x] A5 Regresión, revisión, docs, horas y publicación feature; verificar main inalterada.

Fuera de V1: offline, actualizaciones automáticas, dominios propios, firma comercial del ejecutable, acceso remoto completo. Instalador de laboratorio sin firma comercial debe identificarse así. No instalar sobre perfiles de demo ni usar secretos dentro del paquete. No crear nuevas bases para validar; usar PILOTO existente. Cambios de esquema aditivos propios de activación gestionados por bootstrap SQL, runtime sin DDL; no modifica migraciones ni DB Windows. Aceptación visual a cargo del usuario.

Verificación: Vitest nativo/web, tests C# Arquitectura, compilaciones Linux/web/nativas a .local-backups, pruebas HTTP/SQL de expiración/consumo/concurrencia/crash y aislamiento. Instalador incluye motor de ejecución/periféricos y web, sin repositorio/node_modules de desarrollo/secretos. Backup previo de SaaS antes de aplicar esquema. Referencias oficiales de Electron safeStorage y compiler/portable Inno Setup registradas en runbook final.


## Resultado 11/12/2026

Instalador real completo entregado en installer-20261211-03, Windows 10+ x64, por usuario, sin firma comercial. HTTPS/DPAPI/asistente y reinicio probados sin ventanas; instalación/desinstalación y SerialPort/QR desde bundle aprobados. 282 C#, 161 nativas, 368 web, ESLint/build y mutación de selección de tenant detectada. Se repitió suite web con dos workers sin ampliar timeouts tras contención con compilación/compresión paralela. HTTP/SQL en PILOTO y regresión Torito: códigos, expiración, recuperación y carreras de claim/rotate/open/login; bloqueo común y revalidación de credencial. Segunda pasada de esquema tras renovar worker cierra altas concurrentes durante rollout. Usuario scoped de prueba inactivo, sin ventas; apertura saldo cero cerrada. Source y registros en feature, main intacta. Visual y otra PC física quedan al usuario; no se declaran validados. [Guía y evidencia](../documentacion/despliegue/pos-saas-instalador-activacion.md).
