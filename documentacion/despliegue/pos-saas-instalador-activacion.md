# Instalar una caja POS y conectarla al SaaS

16/12/2026. Feature ArquitecturaNubeSASS. Instalador Windows x64 0.3.0 de laboratorio; no modifica main ni la instalación de La Rústica.

## Paquete entregado

Archivo completo: RI-POS-SaaS-0.3.0-Setup.exe, en C:/Proyectos/Carnicerias/.local-backups/clouddev/installer-20261216-02/. Tamaño 143.615.095 bytes (aprox. 137 MiB). SHA-256 4f2743e8fbd0dffb948c8ca8264564c72531756cb1850272cdbb49e53a8f21d8. manifest.json acompaña al ejecutable. Se puede copiar ese único EXE a la otra computadora; no necesita el repositorio.

Requiere Windows 10/11 x64 y conexión HTTPS al servidor. Incluye Electron 44.5.0, web, QR y módulos de comunicación serial; no requiere Node, .NET, PostgreSQL ni Docker en la caja. Los controladores USB/COM propios del hardware deben estar instalados en Windows cuando correspondan.

Instala para el usuario actual en su carpeta de programas, ofrece acceso directo y desinstalación. Al finalizar, la opción Configurar y abrir RI POS abre el asistente. El instalador del laboratorio no tiene firma digital comercial; Windows puede mostrar su aviso de editor desconocido. La compilación utilizó Inno Setup 7.1.1 portable, firma Pyrsys verificada y huella fijada, sin cambiar herramientas compartidas. Antes de una distribución productiva corresponde resolver firma y licenciamiento comercial del compilador.

## 1. Preparar la empresa y la caja

1. Desde Superadmin, crear empresa y administrador inicial; esperar estado Lista. La empresa tiene su propia base y micrositio.
2. Entrar al micrositio /empresas/CODIGO/ con el administrador de empresa. Crear la primera sucursal y, en Organización, las restantes que correspondan.
3. En Organización, elegir empresa → sucursal → Cajas → Nueva caja.
4. Elegir Código de activación y confirmar. La caja debe estar activa, cerrada y sin tickets abiertos. El código se muestra una vez, vence en 30 minutos y sirve para una instalación. Un código nuevo invalida los pendientes de esa caja.
5. Conservar el código hasta completar la instalación. Al canjearlo, se reemplaza la credencial anterior y se revocan sus sesiones: sirve también para trasladar una caja cerrada a otra PC.

Se exige un administrador de empresa con asignación sin sucursal; un administrador limitado a una sucursal no puede generar estos códigos. Superadmin consulta la estructura, mientras el administrador de la empresa administra sus cajas.

## 2. Instalar y activar en la otra computadora

1. Copiar y ejecutar el EXE. Completar el asistente de instalación y dejar seleccionada la opción para configurar y abrir el POS al finalizar.
2. Confirmar la dirección del servidor. En este laboratorio viene https://10.10.0.7:18444 precargada; se puede editar para otra instalación SaaS.
3. Ingresar el código de activación y pulsar Activar esta caja.
4. El POS guarda la configuración protegida y abre el acceso de la caja. Ingresar con un usuario de esa empresa que tenga permisos para esa sucursal.
5. Configurar/asignar impresora, balanza y lector desde Organización y verificar los puertos reales de esa PC. No se copian los dispositivos físicos de otra computadora.

10.10.0.7 es una dirección privada: la PC debe estar en una red que llegue al Linux, directamente o mediante VPN. Esta entrega no publica el servicio en Internet ni crea DNS, dominios o certificados públicos.

La huella del certificado del laboratorio viene en el paquete como dato público, limitada a ese servidor y su certificado vigente. Con servidor y certificado público válido, se deja vacía la huella avanzada. Al cambiar de servidor no reutilizar una huella ajena: utilizar la que provea su administrador. No se deshabilita globalmente la validación HTTPS ni se instala una raíz en Windows.

## 3. Arranques siguientes y recuperación

El siguiente arranque conserva empresa/sucursal/caja sin pedir nuevamente el código. La credencial y el intento pendiente se cifran con la protección de Windows del usuario de esa PC. No copiar esos archivos a otras computadoras para duplicar una caja.

Si la conexión se interrumpe durante el canje, el asistente ofrece Reintentar activación pendiente en esta PC. Recupera la misma respuesta durante 24 horas si la caja sigue vinculada a esa credencial, sin pedir nuevamente el código. Otra instalación/prueba diferente no puede reutilizarlo. Si venció el código antes de canjearlo, fue reemplazado, cambió la credencial o venció la recuperación, generar uno nuevo desde administración con la caja cerrada.

Se permite una instancia por perfil empaquetado para evitar dos asistentes sobre los mismos archivos. Reinstalar conserva el vínculo del usuario; desinstalar elimina el programa, no borra automáticamente sus datos protegidos. Para una PC nueva o una reasignación se utiliza un código nuevo, sin copiar perfiles.

## Implementación y operación

- Todo el tráfico comercial del cliente se fija a /tenants/CODIGO/api: login, sesiones, health, periféricos, documentos y descargas. El formulario no puede cambiar de empresa por un campo o encabezado. Configuración explícita sin companyCode conserva el comportamiento legado de La Rústica/Torito.
- Tabla aditiva platform_access.terminal_activations, instalada por owner sólo en las bases SaaS verificadas. No agrega migraciones a la base Windows. Código aleatorio de 256 bits con prefijo de empresa; hash en base, credencial de respuesta cifrada con claves del tenant y prueba de instalación guardada sólo como hash.
- Canje transaccional y bloqueo de ciclo de terminal compartido con rotación, desactivación, apertura y login. Revalida credencial/estado después del bloqueo; no reasigna una caja con apertura o ticket. El instante del reintento se obtiene después del bloqueo para aceptar correctamente solicitudes simultáneas de la misma instalación.
- Preparación idempotente antes y después del reemplazo del worker cubre empresas dadas de alta durante el despliegue. Altas nuevas incluyen la tabla antes de publicar la empresa. Readiness específico y endpoints comprueban el esquema. Runtime sigue sin DDL.
- La nueva empresa no hereda certificados ARCA, cuentas de pagos, catálogo o ventas. Su administrador configura las integraciones necesarias. La activación no habilita facturación productiva.

## Verificación inicial del 11/12

282 pruebas C#, 161 nativas y 368 web aprobadas; ESLint de archivos web cambiados, builds Angular/nativo y publicaciones Linux. Una pasada web coincidió con compresión/compilación paralela y agotó el timeout en seis pruebas; se repitió con dos workers y los mismos límites/aseveraciones, sin omitir pruebas ni ampliar timeouts, y pasó completa. Mutación que desviaba todas las peticiones a Torito detectada y restaurada.

Instalación/desinstalación silenciosas en carpeta propia, hash ASAR y carga de SerialPort/QR desde el runtime distribuido comprobados. Sin abrir ventanas del usuario. Electron real con DPAPI Windows en tres procesos: respuesta perdida, recuperación y reinicio; login/cookies/contexto y periféricos contra PILOTO. Asistente probado en jsdom para etiquetas, error/reintento y reanudación. La prueba en otra computadora física y la aceptación visual corresponden al usuario; no se afirma haberlas realizado.

HTTP/SQL en PILOTO: consumo concurrente único, misma prueba recuperable, otra instalación/tenant rechazados, vencimiento/reemplazo/rotación, administrador limitado denegado y canjes coordinados con apertura/rotación. Prueba adicional bloqueó realmente un login de terminal mientras esperaba el canje y comprobó que no sobreviviera la sesión anterior. Caja Instalador se creó en PILOTO para estas pruebas; el usuario temporal de prueba quedó inactivo. Se abrió/cerró una caja con saldo cero para verificar la carrera; no se crearon ventas, pagos, emisiones ni llamadas a proveedores.

## Construcción y pruebas repetibles

Desde la feature y C:/Proyectos/Carnicerias, con las dependencias del repositorio ya instaladas:

~~~text
node tools/Prepare-SaasInstallerToolchain.cjs
node tools/Build-SaasPosInstaller.cjs installer-YYYYMMDD-NN
node tools/Test-SaasPosInstaller.cjs installer-YYYYMMDD-NN
~~~

El tag debe ser nuevo para construir. La preparación descarga el compilador oficial con versión, SHA y firma verificados y lo instala en modo portable dentro de .local-backups/clouddev/installer-toolchain. La construcción usa salidas propias; copia el runtime y el grafo de dependencias productivas del lock existente, sin instalar/podar node_modules compartidos. No incluye credenciales ni perfiles. La prueba no reemplaza un producto SaaS registrado y limpia sólo la instalación cuya ruta coincide con su carpeta de prueba, incluso si falla la comprobación.

Las pruebas de activación Linux están versionadas en deploy/cloud-dev/verify-terminal-activation.py y verify-terminal-login-race.py. Son verificaciones mutables del laboratorio autorizado; no ejecutarlas sobre datos productivos. Evidencia privada del host: activation-verification.json y activation-login-race-verification.json. El smoke Electron versionado en src/Carnicerias.Pos/tests/activation-electron-smoke.cjs utiliza una entrada privada preparada para PILOTO; no colocar códigos/passwords en argumentos ni en Git.

Continuidad offline V1 disponible: [uso y límites](../producto/continuidad-offline-saas.md). Preparar la caja con conexión antes de un corte. Pendientes: conciliación multicaja, actualizaciones automáticas, dominios propios y soporte remoto integral. El instalador no certifica una salida productiva.

Referencias: [safeStorage Electron](https://www.electronjs.org/docs/latest/api/safe-storage/), [verificación del compilador](https://jrsoftware.org/inno-setup/downloads/verify), [parámetros de instalación](https://jrsoftware.org/inno-setup/documentation/topic_setupcmdline.htm), [Windows mínimo](https://jrsoftware.org/inno-setup/documentation/topic_setup_minversion.htm).

## Retoma después de la demo — 16/12/2026

RI POS SaaS 0.2.1 incorpora los cambios de main: marca RI POS, comprobantes/reimpresión, devolución no fiscal, cuenta corriente separada del receptor fiscal y buzón ARCA. El instalador, aplicación empaquetada y accesos directos muestran RI POS. Conserva el identificador de aplicación y carpeta de instalación de V1 para mantener el vínculo del usuario.

Compilaron API/Bootstrap Linux y Angular/Electron. Pasaron 291 pruebas C#, 164 nativas y 383 web. Instalación/desinstalación silenciosas, hash ASAR y carga QR/SerialPort comprobados sin abrir ventanas. Paquete de entrega en la ruta indicada arriba; los artefactos de construcción permanecen en el worktree de la feature.

Linux actualizado a carnicerias/saas-api:416c31b9872b y Bootstrap del mismo tag; certificado y credenciales conservados. Se respaldaron las dos bases existentes y claves antes del cambio y se verificó TOC. HTTP comprobó login, catálogo, cookies, terminales/sucursales, rutas y rechazo de manipulación; no se emitieron ventas ni llamadas a proveedores. La restauración real sigue pendiente.

No se incorporó funcionamiento offline en esta entrega. El siguiente bloque se ordena en [continuidad offline](../../tasks/saas-continuidad-offline-todo.md). La auditoría de dependencias del 16/12 conserva hallazgos conocidos: POS13 (1 crítico,6 altos,6 moderados), Web25 (1 crítico,7 altos,17 moderados); no se modificaron lockfiles/dependencias compartidas ni se afirma aptitud productiva.


## Preparación de PCs separadas — 17/12/2026

El paquete entregado installer-20261216-02 (0.3.0,16/12 10:23) es anterior a Clover y ajustes posteriores de cobro. Regenerar y verificar un paquete con la feature actual antes de distribuir estas pruebas. La migración de RUSTICA no requiere un instalador por empresa: el código de activación determina empresa/sucursal/caja.

Preparar Windows10/11x64 con acceso a10.10.0.7:18444 por LAN/VPN, usuario Windows habitual y controladores de periféricos. No necesita servidor ni base en la caja. Cada PC debe tener su caja propia y código de un uso. Para trasladar A/B/C migradas, cerrar antes sus operaciones, sincronizar pendientes y generar código desde Organización; no copiar los perfiles del lanzador local. El canje deja inválida la credencial del equipo anterior. No se han cerrado ni reasignado automáticamente cajas por esta consulta.
