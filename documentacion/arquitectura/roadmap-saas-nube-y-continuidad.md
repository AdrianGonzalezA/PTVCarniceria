# Roadmap SaaS en la nube y continuidad por caja

**Fecha:** 10/12/2026. **Rama:** feature/ArquitecturaNubeSASS.

**Estado:** plan de evolución con primer laboratorio online Torito desplegado el 10/12. API compartida, Superadmin, base por empresa y micrositios verificados con Torito/PILOTO. Instalador Windows y activación disponibles desde el 11/12; continuidad offline pendiente; sin certificación productiva.

**Continuidad elegida:** cajas independientes durante el corte, sincronización posterior y eventos de conciliación.

**Identidad confirmada por el PO el 10/12/2026:** un tenant corresponde a una empresa con un único CUIT y varias sucursales.

**Demo:** viernes 11/12/2026 desde main; main y sus datos/configuración de presentación se conservan. El contenedor de la base local sólo se inició con autorización para leer catálogos; los despliegues nuevos están aislados en Linux.

## 1. Conclusión de viabilidad

La evolución es técnicamente viable conservando .NET, PostgreSQL, Angular y Electron. Recomiendo administración SaaS central, API de negocio en contenedores y una base PostgreSQL por tenant, inicialmente en infraestructura compartida. Cada PC conserva Electron, sus periféricos y almacenamiento local durable para continuar trabajando.

El mayor esfuerzo es la continuidad desconectada y su conciliación, no Docker. El POS actual confirma contra un servidor: cambiar su URL o guardar una lista de peticiones no resuelve el modo offline.

La nube será autoridad de los datos maestros y del libro consolidado. Durante una desconexión, los hechos aún no enviados sólo existen en la caja que los registró. El almacenamiento local es obligatorio, pero no será una réplica completa del tenant ni un servidor de sucursal.

La viabilidad comercial depende de escala, presupuesto y nivel de servicio. La salida productiva con venta desconectada exige contingencia fiscal y soporte efectivo del adquirente/terminal para pagos diferidos. No se promete aprobación bancaria ni autorización fiscal sin los mecanismos correspondientes.

## 2. Decisiones recibidas y asuntos del PO

| ID | Tema | Decisión / estado | Consecuencia |
| --- | --- | --- | --- |
| D01 | Empresa y CUIT | Confirmado por el PO el 10/12: un único CUIT con varias sucursales | Tenant y empresa/emisor tienen relación 1:1. Una base por tenant contiene sus sucursales y cajas. Varios CUIT dentro de un tenant quedan fuera de V1. |
| D02 | Varias cajas sin nube | Confirmado: independientes; sincronizan y concilian eventos | Sin coordinador local ni base compartida por LAN. Datos comerciales provisionales durante el corte. |
| D03 | Duración del corte | Configurable; minimizarla | Política versionada por tenant/sucursal/caja, con avisos, límites y escalamiento. Sin cantidad de horas universal. |
| D04 | Continuidad del servicio | Verificar después y continuar atendiendo | Registrar operaciones/pagos pendientes bajo política de riesgo; separar venta, autorización fiscal y acreditación. |
| D05 | Escala, nube productiva y presupuesto | A definir; desarrollo localizado en D07 | Proveedor productivo, capacidad, SLA y precio mensual quedan abiertos. |
| D06 | IA/Codex inicial | Aceptada la propuesta: diagnóstico, acciones controladas y cambios revisados | Sin acceso autónomo irrestricto a dinero, fiscalidad, datos ni despliegues. |
| D07 | Servidor de nube de desarrollo | Confirmado por el usuario: Linux con Docker en 10.10.0.7; cajas/sucursales simuladas en LAN | Laboratorio inventariado; base Docker propia desplegada según D09. No equivale a nube pública productiva. |
| D08 | Protección de la demo | Reafirmado por el usuario: nada de esta evolución puede afectar la demo del 11/12 | Desarrollo y despliegues exclusivamente aislados en la feature y el Linux. No modificar main, base, servicios, periféricos ni configuración del entorno de presentación. |
| D09 | Base cloud de desarrollo | Autorización explícita del 10/12: base nueva en Docker Linux, sin tocar la actual | carnicerias_saas_dev en contenedor/volumen propios; vacía, PostgreSQL 18.7, loopback 55434, rol sin privilegios elevados, 512 MiB/0,5 CPU. Persistencia y reintento verificados; 17 contenedores anteriores sin cambios. |

Antes de producción, el PO definirá importes máximos pendientes por caja/cliente, autorizaciones de excepción, tratamiento del crédito excedido y responsabilidad por rechazos. Son parámetros comerciales que no debe inventar el desarrollador.

## 3. Punto de partida contrastado con el repositorio

Base revisada: feature 8b8806a y main 6693dfd. La feature incluye la carga documentada de panes; los datos aplicados están en la base compartida, independientemente de la rama Git.

| Componente | Reutilizable | Cambio necesario |
| --- | --- | --- |
| API .NET y dominio | Catálogo, precios, IVA, clientes, caja, stock, ventas, devoluciones y cálculos | Extraer servicios reutilizables; resolver tenant/ámbito por petición, sin sucursal fija global. |
| Confirmación | Transacciones serializables, snapshots y reintento por hash | Ingestión de hechos offline; los endpoints actuales necesitan estado central disponible. |
| Empresa/sucursal/caja | IDs, permisos y dispositivos | Directorio SaaS con relación 1:1 tenant–empresa/CUIT; conservar CompanyId y validar sucursal/caja dentro de su empresa. |
| Electron | Interfaz empaquetada, periféricos, PDF y credencial protegida | Motor local, journal, sincronizador, activación y actualizaciones firmadas. |
| Portal central | Identidades separadas y consulta de sucursales | Administración de plataforma. Hoy no es un control SaaS ni una réplica comercial. |
| Integraciones | ARCA, padrón independiente, Mercado Pago y configuración Clover | Workers, webhooks, secretos aislados y validación productiva. |
| Instalación | Publicación API/web y Electron portable Windows | Imágenes Docker, instalador y canal de actualización. |
| Diagnóstico | Diagnóstico nativo básico y seguridad Electron | Telemetría por terminal, consola y recuperación controlada. |

Fuentes internas: [arquitectura actual](arquitectura-solucion-estado-actual.md), [contrato por sucursal](../../SPEC-despliegue-sucursal.md), [API](../../src/Carnicerias.Api/Program.cs), [confirmación](../../src/Carnicerias.Api/Sales/SaleConfirmationEndpoints.cs), [aprovisionamiento](../../src/Carnicerias.Infrastructure/PosTerminalProvisioningService.cs), [credencial](../../src/Carnicerias.Pos/src/terminal-credential.ts), [publicación](../../tools/Publish-BranchLab.ps1) y [diagnóstico](../../src/Carnicerias.Pos/src/diagnostic.ts).

La revisión de archivos versionados no encontró Dockerfile/Compose ni un journal SQLite o motor de sincronización. No se ejecutaron migraciones, ventas, altas cloud ni nuevas bases para este análisis.

## 4. Qué hacen los POS de nube ante un corte

Fuentes oficiales consultadas el 10/12/2026. Se comparan patrones; no se afirma disponibilidad de sus adquirentes, dispositivos o condiciones en Argentina.

| Sistema | Comportamiento publicado | Aplicación al proyecto |
| --- | --- | --- |
| Shopify POS | Efectivo y medios manuales offline; tarjetas como capacidad adicional habilitada con hardware compatible, permisos y límites. Pago pendiente, con posible rechazo posterior. [Tarjetas](https://help.shopify.com/en/manual/sell-in-person/shopify-pos/selling-offline/offline-payments), [medios manuales](https://help.shopify.com/en/manual/sell-in-person/shopify-pos/selling-offline/offline-checkout). | Separar venta de aprobación y mostrar pendientes. |
| Square | Pago offline pendiente; al reconectar puede completarse o rechazarse. El comercio asume riesgo de rechazados, vencidos y disputados. Advierte sobre pérdida de pendientes al desinstalar/eliminar datos. [Guía](https://squareup.com/help/gb/en/article/8551-view-offline-payments). | Plazos del proveedor, protección del journal y diferencias auditadas. |
| Lightspeed Retail X | Precarga/sincronización inicial y autenticación previa; funciones y pagos integrados limitados. Luego sincroniza las ventas pendientes. [Guía](https://x-series-support.lightspeedhq.com/hc/en-us/articles/25534272395163-Selling-in-offline-mode). | Preparar la caja antes del primer corte y declarar límites. |
| Clover | REST Pay contempla offline en ciertos dispositivos/configuraciones y regiones; Go SDK declara que no admite Store-and-Forward. [REST Pay](https://docs.clover.com/dev/docs/handling-offline-payments), [Go](https://docs.clover.com/dev/docs/clover-go-offline-payments). | Confirmar modelo, API, país y adquirente; la marca sola no garantiza soporte. |

Un POS comercial puede seguir vendiendo con datos locales y conciliar después. Esto no elimina el riesgo económico ni las obligaciones argentinas. La configuración Clover actual tampoco demuestra cobro offline físico implementado.

Requisito propio: las ventas ordinarias pendientes deben sobrevivir al reinicio de la PC; no depender sólo de memoria/caché del navegador. Para tarjetas, también se respetarán las condiciones de retención/reinicio del terminal autorizado.

## 5. Arquitectura propuesta

```mermaid
flowchart TB
  O["Operador SaaS / SuperAdmin"] --> C["Administración de plataforma"]
  A["Administradores del grupo"] --> W["Portal de negocio"]
  C --> CP["Control de tenants, instalaciones y versiones"]
  CP --> DIR[("Directorio de plataforma")]
  W --> API["API de negocio .NET en Docker"]
  API --> RES["Resolver tenant autenticado y ámbito"]
  RES --> D1[("PostgreSQL tenant A")]
  RES --> D2[("PostgreSQL tenant B")]
  API --> WORK["Workers de sincronización, fiscalidad y pagos"]
  WORK --> EXT["ARCA / Mercado Pago / adquirentes"]
  CP --> SEC["Gestión de secretos y claves"]
  WORK --> SEC
  E1["Caja 1: Electron, motor local y journal"] -->|HTTPS saliente| API
  E2["Caja 2: Electron, motor local y journal"] -->|HTTPS saliente| API
  E1 --- P1["Balanza, lector e impresora propios"]
  E2 --- P2["Periféricos propios"]
  E1 -->|Conexión saliente autenticada| SUP["Soporte y telemetría"]
  E2 -->|Conexión saliente autenticada| SUP
  SUP --> IA["IA de diagnóstico y herramientas controladas"]
```

Las cajas no dependen unas de otras ni comparten archivos de base de datos. Los workers respetan el mismo enrutamiento/aislamiento de tenant. El diagrama representa el objetivo, no componentes ya desplegados.

### Tenant, emisor y sucursal

Definición confirmada por el PO: **tenant = empresa cliente del SaaS = un único CUIT**. La empresa puede tener varias sucursales/carnicerías y cada sucursal varias cajas. En este plan, “grupo” es el conjunto de sucursales de esa misma empresa, no un agrupamiento de razones sociales distintas.

Jerarquía: operador SaaS → tenant/empresa con un CUIT → sucursales → cajas. La base del tenant reúne los datos de todas sus sucursales; no se crea una base por sucursal. Las listas, permisos, configuración y datos operativos mantienen los ámbitos que correspondan a empresa/sucursal/caja.

Mantener CompanyId como identidad de la empresa/emisor durante la migración. El directorio vincula TenantId y CompanyId en relación 1:1; no asumir que los UUID deben ser iguales ni renumerar históricos. La caja debe acreditar una sucursal perteneciente a esa empresa. Los puntos de venta y la numeración fiscal seguirán sus reglas propias dentro del mismo emisor.

No se implementará soporte de varios CUIT en un tenant en V1. Si se incorpora otra empresa/CUIT, tendrá su propio tenant y base. Una futura agrupación entre razones sociales requerirá otra decisión de alcance y permisos; no se habilitará automáticamente por nombre comercial.

### Bases separadas frente a tablas compartidas

| Opción | Ventaja | Costo / límite |
| --- | --- | --- |
| Base por tenant en PostgreSQL compartido | Separación operativa y extracción/restauración más claras; permite mover un cliente | Automatizar altas, migraciones, pools y respaldos de muchas bases; el servidor sigue compartido. |
| Tablas compartidas con TenantId | Menos bases; recursos compactos | Cada consulta/job/exportación debe aislar correctamente; una omisión afecta a otro cliente. |
| Instancia dedicada por tenant | Mayor separación de recursos y mantenimiento | Costo fijo y operación mayores; reservar para escala/contratos que lo exijan. |

Recomendación propuesta: base por tenant con aplicación compartida; no desplegar toda la aplicación por cliente al inicio. Conservar permisos de empresa/sucursal dentro de cada base. Separar también cachés, documentos, colas, logs y respaldos.

La decisión pondera los factores de [almacenamiento multitenant de Microsoft](https://learn.microsoft.com/en-us/azure/architecture/guide/multitenant/approaches/storage-data); no implica elegir Azure.

### Control de plataforma y datos comerciales

El directorio guarda tenant, estado, plan, región, referencia segura a base, versión de esquema e instalaciones. Las ventas y clientes comerciales quedan en su tenant.

La API resuelve base desde una identidad validada; no acepta una cadena de conexión ni tenant arbitrario del navegador. Verifica además emisor, sucursal y dispositivo. Cachés, jobs, webhooks, PDFs, logos, respaldos y URLs temporales deben incluir el ámbito.

Alta reintentable: solicitada → aprovisionando → lista, o fallida con diagnóstico. La API comercial no crea bases: un aprovisionador acotado/auditado usa ese privilegio. Suspender una suscripción no borra operaciones pendientes ni impide su recuperación autorizada.

Se adopta la separación de [plano de control SaaS](https://learn.microsoft.com/en-us/azure/architecture/guide/multitenant/considerations/control-planes), que la central actual todavía no implementa.

## 6. Docker, nube y operación

- Monolito modular de negocio y procesos de trabajos cuando hagan falta. No empezar con microservicios, Kafka o Kubernetes sin necesidad medida.
- Imágenes Linux reproducibles de API/web y workers. Incluir plantillas compartidas de comprobantes; excluir certificados, credenciales y respaldos del contexto/imagen.
- Validar en Linux PDF/QR, fuentes, cultura es-AR, certificados, rutas y cifrado. El funcionamiento en Windows no certifica esos componentes.
- Preferir PostgreSQL administrado si lo permite el presupuesto; en contenedor es posible asumiendo volúmenes, operación, recuperación y disponibilidad. El cliente no instalará Docker ni PostgreSQL.
- Compose sirve para validar y para un primer despliegue controlado. Una sola máquina sigue siendo un punto de fallo, no alta disponibilidad. [Docker producción](https://docs.docker.com/compose/how-tos/production/).
- Separar desarrollo, homologación, piloto y producción; TLS, base privada, imágenes por versión/digest y comprobaciones de salud.
- Persistir/proteger Data Protection y claves entre réplicas/reinicios. Secretos en gestor dedicado, sin PFX/tokens en imágenes. [Data Protection](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-10.0), [secrets Docker](https://docs.docker.com/compose/how-tos/use-secrets/).
- Acotar conexiones: tenants activos × pools por réplica × réplicas/workers. No crear un pool ilimitado por petición. [Npgsql](https://www.npgsql.org/doc/basic-usage.html).

Un volumen persistente no es un respaldo. Definir copias fuera del host, cifrado, retención y ensayos de recuperación. [Docker volúmenes](https://docs.docker.com/engine/storage/volumes/), [respaldo PostgreSQL](https://www.postgresql.org/docs/current/backup.html).

Cada restauración genera una nueva época de recuperación del tenant en el control de plataforma, que no se revierte con su backup. Invalidar/reconstruir cursores de sincronización afectados, anunciar esa época a las cajas y recuperar operaciones desde el archivo durable independiente, aunque la PC original se haya perdido o haya purgado copias ya confirmadas.

El procedimiento de restauración debe considerar operaciones que ya se enviaron a bancos o ARCA después del punto recuperado. Pausar los efectos externos, reconstruir/conciliar con el archivo durable de operaciones, las cajas y los proveedores, y reanudarlos tras verificar su identidad. Reproducir jobs desde un backup sin esta comprobación puede duplicar cobros o documentos.

PITR administrado puede restaurar la instancia completa. Recuperar un tenant podría exigir restaurar en un entorno aislado y extraer su base; no prometer PITR individual sin verificar al proveedor. Incluir archivos y claves necesarias para leerlos.

### Laboratorio de nube de desarrollo: 10.10.0.7

Definido por el usuario el 10/12/2026: **10.10.0.7 es el servidor Linux con Docker que representará nuestra nube de desarrollo**. Inventario remoto realizado posteriormente el 10/12: host RI-VM compartido, 2 CPU, aproximadamente 5,8 GiB RAM, Docker 29.1.2 y Compose 2.40.3. Esto resuelve el destino del laboratorio, no el proveedor ni la capacidad de la futura nube productiva.

| Lugar | Papel en el laboratorio | Aislamiento esperado |
| --- | --- | --- |
| Linux/Docker 10.10.0.7 | API/web SaaS, workers y persistencia de desarrollo según las fases aprobadas | Proyecto Docker propio, redes/volúmenes/secretos identificados y puertos elegidos después del inventario |
| PCs de la LAN | Cajas de sucursales simuladas de una empresa/tenant con un único CUIT | Identidad, perfil, journal y periféricos por caja; sin servidor por sucursal |
| Otro tenant de prueba futuro | Verificar que otra empresa no acceda a la anterior | Datos y credenciales separados, dentro del entorno que se autorice |
| Entorno actual de La Rústica/main | Demo del 11/12/2026 | No reutilizar sus perfiles, credenciales, servicios o base para experimentar |

Ejemplo de distribución lógica: empresa A/CUIT A → sucursal A1 con cajas 1 y 2, y sucursal A2 con caja 3. Se puede ensayar más de un perfil nuevo en una misma PC, pero eso no acredita independencia física ni sustituye las pruebas multicaja reales. No copiar perfiles ya aprovisionados de la demo.

El acceso por LAN a 10.10.0.7 no reproduce latencia, pérdida ni fallos de Internet. Añadir pruebas acotadas al entorno SaaS: corte de una caja mientras otra sigue conectada; corte de todas las cajas de prueba; nube de prueba caída con Internet disponible; retraso/pérdida de respuestas; reconexión y conciliación de dos sucursales. No aplicar cortes globales a la LAN ni al puesto de presentación.

Antes de desplegar: inventariar versión/distribución Linux, arquitectura, CPU/RAM, almacenamiento libre, Docker, servicios/redes/volúmenes/puertos existentes y destino de respaldos. Definir acceso administrado, DNS de desarrollo y TLS confiable para las cajas. No desactivar validaciones de seguridad del POS para aceptar un certificado.

El usuario autorizó después una base nueva sin tocar la actual (D09). Se desplegó carnicerias-saas-dev con volumen, red, secretos y límites propios; no se migró carnicerias_test_visual. Ver [despliegue y evidencia](../../deploy/cloud-dev/README.md). Evitar detener Docker globalmente o reutilizar recursos de otros proyectos.

## 7. Aprovisionamiento sencillo

1. El operador SaaS da de alta la empresa/tenant con su único CUIT y su administrador.
2. Configura ese emisor y crea sus sucursales y cajas con permisos, listas, IVA, marca, integraciones y política offline.
3. Genera invitación de activación de un solo uso, con vencimiento y destino fijo de tenant/sucursal/caja.
4. Entrega un instalador Windows firmado con Electron, interfaz, motor local y diagnóstico.
5. El usuario ingresa el código; el servicio confiable vincula la PC y emite identidad propia del dispositivo.
6. Precarga catálogo/configuración, verifica persistencia local y configura/prueba periféricos con el usuario.
7. Muestra “Caja lista” sólo después de completar verificaciones. Primera activación con Internet.

La invitación no es credencial permanente. No copiar perfiles entre PCs ni entregar acceso SQL, PFX fiscales o tokens maestros. Reponer una PC tiene un procedimiento distinto para recuperar y conciliar operaciones anteriores.

La nube administra la configuración lógica de periféricos; cada PC resuelve COM/USB y abre sus dispositivos. Identificar modelo/serie cuando sea posible. Algunos drivers y sustituciones físicas requieren intervención local.

Actualizaciones firmadas y por canales/lotes, comenzando por una caja piloto; compatibilidad de protocolo y migraciones locales recuperables. No interrumpir ventas ni borrar journal para actualizar. Elegir instalador/updater con [Electron](https://www.electronjs.org/docs/latest/api/auto-updater); no atribuir al sistema actual un MSI o autoactualizador existente.

## 8. Continuidad local y propiedad de datos

### Qué vive en cada lugar

| Nube | PC de caja |
| --- | --- |
| Maestros oficiales, permisos, políticas y configuración versionados | Copia operativa mínima de su ámbito, con fecha/versión |
| Libro consolidado y comprobantes autorizados | Journal de hechos aún no confirmados por nube y recibos disponibles |
| Historial de clientes y cuentas | Datos mínimos autorizados; no toda la información del grupo |
| Integraciones, secretos fiscales/pasarelas y auditoría global | Identidad y permisos offline protegidos; sin PAN/CVV ni PFX maestro |
| Administración, conciliación y soporte central | Periféricos, archivos locales y diagnóstico temporal |

Propuesta a validar: motor local empaquetado por caja, reutilizando reglas .NET de importes/IVA y servicios extraídos del dominio; SQLite como almacenamiento mediante IPC restringido. El PoC decidirá el costo del proceso auxiliar .NET frente a otra implementación. No duplicar silenciosamente reglas financieras en TypeScript.

SQLite no cifra por defecto toda la base: seleccionar/probar mecanismo, licencia y recuperación de claves. safeStorage puede proteger claves con el sistema operativo, pero no cifra por sí mismo el journal ni protege de todo software del mismo usuario. [Electron safeStorage](https://www.electronjs.org/docs/latest/api/safe-storage).

No compartir SQLite por red: WAL requiere procesos en el mismo host. Usar transacciones y durabilidad apropiada para dinero; no desactivar sincronización de disco para mejorar un benchmark. Probar disco lleno, corte y recuperación. [SQLite WAL](https://www.sqlite.org/wal.html).

### Activación coherente de maestros

Descargar snapshots/deltas versionados de catálogo, precios, IVA, permisos y política, incluyendo bajas y un punto de consistencia. Validar su integridad y activar el conjunto compatible en una transacción local; ante descarga incompleta se conserva la última versión completa. No combinar el precio de una versión con el IVA de otra. Las ventas abiertas/concluidas conservan los snapshots que les correspondan.

Las proyecciones de stock/caja deben indicar qué operaciones locales ya incluyen. Al recibir un estado cloud actualizado, retirar su efecto provisional en la misma transacción que activa el nuevo estado, para no descontar dos veces una venta que ya figura en nube. No sobrescribir borradores ni la cola con una nueva precarga.

### Política configurable, sin interrupción general de la atención

Distinguir duración objetivo/avisos, vigencia de autenticación, límites monetarios de riesgo y límites obligatorios de fiscalidad/proveedor. No es un temporizador único que apaga toda la caja.

Permitir las operaciones comerciales habilitadas y mostrar última sincronización/pendientes. Una falla de un medio de pago no bloquea automáticamente los demás. Registrar excepciones de supervisor cuando corresponda.

La revocación de una caja o permiso no puede aplicarse instantáneamente mientras está desconectada: su vigencia local acota esa exposición. La primera activación, cambio de tenant y reposición de identidad requieren conexión y un circuito auditado; nunca reasignar una caja a otro cliente borrando sus pendientes.

La caja debe poder reiniciarse desconectada y recuperar borradores/movimientos dentro de esa política. No ofrecer operación ilimitada: sin activación previa, datos válidos, espacio o journal íntegro no puede prometerse registro durable. La política del POS tampoco extiende límites del adquirente o autorizaciones fiscales. El PO fijará valores y tolerancias antes del piloto.

## 9. Qué se mantiene y qué se pierde sin conexión

Distinguir cuatro fallas: Internet de sucursal; nuestra nube con Internet disponible; ARCA/pasarela; y PC/periférico. Cada caja identifica el estado y evita esperas largas por cada artículo ante un servicio caído.

| Función | Durante el corte | Al reconectar |
| --- | --- | --- |
| Búsqueda, EAN/PLU y peso | Catálogo/precios locales versionados y periféricos propios | Actualizar maestros; conservar snapshots de ventas |
| Tickets A–D y efectivo | Persistencia y confirmación comercial local | Ingestión sin duplicar venta, caja o inventario |
| Impresión y copia | Documentos guardados localmente; diseños actuales | Incorporar autorizaciones/copias faltantes |
| ARCA: CAE, NC y padrón | Contingencia habilitada y datos locales/manuales necesarios; no inventar CAE ni resultados | Conciliar emisión original y completar consultas/documentos |
| Tarjeta en terminal con conexión propia | Registrar referencia/evidencia del cobro externo | Confirmar con adquirente o revisión autorizada |
| Tarjeta Store-and-Forward | Sólo con terminal/SDK/adquirente contratado que lo admita | Procesar/conciliar según proveedor; posible rechazo |
| Transferencia declarada | Continuar bajo riesgo aceptado, como pendiente, con evidencia | Vincular movimiento real o abrir diferencia |
| Mercado Pago QR/Point integrado | Sin servicio necesario no se garantiza crear/verificar una orden. Un QR externo o cobro manual es otro circuito | Consultar la misma orden; no crear otro cobro por timeout |
| Cuenta corriente/saldo a favor | Admitir según límites y autorización de riesgo; saldo provisional | Conciliar exceso o consumo simultáneo sin ocultar deuda |
| Devolución | Capturar solicitud/evidencia; excepciones de dinero/stock según política | Validar saldo original, NC y reintegro; revisar colisiones |
| Reintegro bancario | Solicitud local no equivale a dinero devuelto | Ejecutar/conciliar una vez cuando responda el proveedor |
| Apertura/cierre de caja | Habilitables con política/identidad local; conteo y cierre provisional | Conciliar antes de rendición definitiva |
| Recepción, transferencias, producción y maestros | Online en V1; eventual captura de evidencia si se amplía alcance | Extensión por módulo y con sus reglas |
| Administración e informes globales | La caja opera; la web cloud no está disponible o está incompleta | Mostrar cobertura/último contacto, nunca un parcial como total |
| Correo de comprobante | Guardar solicitud; entrega pendiente | Enviar con proveedor configurado y registrar resultado |
| Soporte remoto/IA | Diagnóstico local y evidencia en cola; sin red no hay acceso en vivo | Subir evidencia y habilitar herramientas autorizadas |

Crédito y devoluciones pueden recibir solicitudes y excepciones comerciales, sin fingir que conocemos saldos globales actuales. Definir qué excepciones quedan habilitadas y quién asume el riesgo. Si se acepta un reintegro físico excepcional, conservar el movimiento real y revisarlo; no generar una segunda devolución automáticamente.

La solicitud de correo existe en la venta actual; la entrega por proveedor debe verificarse/implementarse por separado. Tener un campo email no acredita que ya se envíen facturas.

### Estados visibles

Separar al menos cuatro ejes: **venta registrada**, **pago declarado/verificado/rechazado**, **comprobante pendiente/autorizado** y **sincronización pendiente/aplicada/en revisión**. Continuar atendiendo no implica mostrar “pago aprobado” o “factura autorizada” sin evidencia.

En la nube, el último contacto de una caja desconectada no permite conocer cuántas ventas nuevas hizo. Marcar información incompleta; no tratar como cero lo desconocido.

## 10. Sincronización y conciliación por eventos

### Contrato de registro

Cada venta obtiene una identidad de negocio durable en la caja antes del primer intento online. El journal se usa también cuando hay conexión: ambos caminos, online y offline, comparten ese ID y el mismo contenido sellado. El paso a offline no genera una venta nueva ni cambia el espacio de deduplicación. Una respuesta online perdida deja resultado incierto para esa operación; la caja puede atender la siguiente con otro ID mientras concilia la anterior.

Cada hecho lleva tenant, emisor/CompanyId, sucursal, terminal, usuario, ID de operación, secuencia durable por dispositivo, versión de esquema/política, fecha local y recepción cloud. La hora de la PC no será el único orden ni árbitro de conflictos. La nube mantiene una unicidad de negocio por tenant/ID de operación entre ambos canales y su vínculo con terminal/origen; recuperarlo desde otra PC no crea otra operación.

En una transacción local se guardan venta, renglones, impuestos/precios capturados, medios declarados, movimientos y evento pendiente. Mantener aritmética decimal coherente con el servidor; no acumular dinero con coma flotante.

Transportar al menos una vez y deduplicar por la identidad de negocio anterior, verificando contenido y origen. Mismo ID/contenido devuelve el resultado anterior; mismo ID con otro contenido genera incidente. Acusar recepción sólo después de persistir durablemente.

Antes de acusar recepción cloud debe existir una copia recuperable del evento en un archivo durable de operaciones separado de la base transaccional y de su restauración, junto con el estado de recepción/deduplicación. No se presume atomicidad entre dos almacenes: elegir un protocolo reintentable, por ejemplo archivo durable primero y aplicación transaccional después, y probar sus puntos de fallo. Los intentos/resultados de efectos externos también se registran con identidad estable; un efecto incierto se consulta al proveedor antes de repetirlo.

Estados: pendiente local → recibido durablemente en nube → aplicado / aplicado con incidencia / requiere revisión. El acuse de transporte no acredita dinero ni autorización ARCA. Separar recepción durable de aplicación al libro comercial y preservar evidencia de ambos resultados.

No borrar pendientes por cerrar sesión, actualizar, reintentar o reinstalar. Purgar copias locales confirmadas sólo después de comprobar la copia recuperable cloud y el plazo local acordado. El archivo independiente debe retener eventos al menos durante la ventana máxima de restauración más la ventana de carga offline y el margen de incidentes; los valores se fijan antes del piloto y respetan conservación fiscal/legal. No permitir una restauración anterior al horizonte que se puede reconstruir.

No reenviar ciegamente los POST actuales de checkout: dependen de borradores, reservas y caja del servidor. Crear ingestión de hechos offline válida bajo la política al originarlos, conservando ventas ya realizadas y generando diferencias cuando no cumplan el estado central actual.

### Reglas de conciliación

| Conflicto | Tratamiento |
| --- | --- |
| Dos cajas venden con stock antiguo | Conservar ambas ventas/movimientos; stock provisional/negativo o diferencia a resolver. No descartar una venta entregada. |
| Pieza trazable vendida por dos cajas | Incidente con evidencia y resolución auditada. Evaluar asignación previa a caja o excluir esa excepción para piezas críticas. |
| Precio/IVA cambia durante el corte | Conservar versiones/snapshots; advertir vencimiento de catálogo. No recalcular el pasado con precios nuevos. |
| Crédito consumido simultáneamente | Mantener cargos y abrir exceso de riesgo; no ocultar deuda ni cobrar otra vez automáticamente. |
| Pago declarado se verifica rechazado/inexistente | Venta conservada y caso de cobranza/pérdida; no convertir el medio a efectivo. |
| Respuesta perdida después de commit | Consultar/repetir la misma identidad; nunca generar otra venta, cobro o CAE por desconocer el resultado. |
| Dos devoluciones sobre el mismo saldo | Límites/revisión; no duplicar NC, restitución o reintegro. Si se entregó dinero dos veces, documentar la diferencia. |
| Cliente offline coincide por CUIT con otro | Vincular identidades con control de conflictos, preservando datos del comprobante e historial. |
| Evento inválido/dependencia faltante | Conservar en revisión autenticada, informar motivo y reintentar por operación; no perder el lote ni marcar aplicado lo pendiente. |

Ejemplo: la última sincronización muestra 2 kg; caja A vende 1,5 kg y caja B 1 kg. Se conservan 2,5 kg vendidos y se abre diferencia de 0,5 kg. La conciliación no crea mercadería ni borra una venta para ocultar el faltante.

También hace falta outbox cloud para iniciar efectos externos tras commit e inbox/deduplicación para respuestas/webhooks. Validar el mecanismo del proveedor y correlacionar tenant, cuenta y orden; no confiar en un tenant indicado por un mensaje externo. [Mercado Pago Point](https://www.mercadopago.com.ar/developers/es/docs/mp-point/notifications).

## 11. Fiscalidad argentina y pagos

El registro comercial puede continuar bajo política, pero no convierte un comprobante pendiente en fiscalmente autorizado.

La guía vigente de ARCA indica CAEA como primera alternativa de contingencia para quienes emiten por WebService con CAE, bajo RG 5782, con otras modalidades sujetas a condiciones. Es excepcional y exige información posterior. No asumir que un ticket no fiscal seguido de CAE posterior siempre cumple. [ARCA contingencias](https://arca.gob.ar/fe/emision-autorizacion/contingencias.asp).

Entregable obligatorio: diseño fiscal validado para contribuyentes/tipos del piloto, puntos de venta, numeración, CAEA cuando corresponda, vencimientos, reporte y caída prolongada. El ID interno/journal no reemplaza numeración fiscal.

Coordinar CAE online por emisor, ambiente, punto de venta y tipo. Si la respuesta es incierta, consultar antes de otra autorización. La contingencia offline necesita una estrategia aprobada que evite colisiones entre cajas independientes.

Credenciales en nube por tenant/emisor/ambiente. Mantener independiente el certificado de consulta del padrón real y el de facturación en homologación; uno no transforma el otro en facturación productiva.

No guardar PAN, CVV ni información cruda de tarjetas en nuestro journal ni enviarla a IA. Store-and-Forward sólo mediante la plataforma del adquirente/terminal autorizado; no fabricar un capturador propio copiando el concepto de Square o Shopify.

Para Mercado Pago/Clover, validar producto, API, país, adquirente, modelo y entorno. La política de continuidad permite otros medios o registro pendiente bajo riesgo aceptado; no fabrica acreditación ni extiende vencimientos del proveedor.

## 12. Soporte remoto e IA

Objetivo: resolver remotamente los incidentes de software/configuración que lo permitan. Sin energía, conectividad alternativa o colaboración para papel/cables/hardware, no puede garantizarse acceso en vivo ni reparación física.

Primero una consola con versiones, último contacto, cola/antigüedad, resultados de sincronización, disco, motor local/periféricos y servicios externos. Correlación por tenant/sucursal/terminal/operación, con fechas argentinas visibles.

Un agente ligero de Windows puede diagnosticar por conexiones salientes incluso con POS cerrado. Permisos definidos, sin puertos públicos entrantes ni shell arbitrario. Si se incorpora control remoto de escritorio, elegirlo por separado con consentimiento, acceso temporal y auditoría.

| Nivel | Primera etapa | Límite |
| --- | --- | --- |
| Diagnóstico | IA resume evidencia redactada, correlaciona y propone causa/procedimiento | Sin secretos ni consultas indiscriminadas entre clientes |
| Operación | Herramientas acotadas: estado, conectividad, reintento de sincronización idempotente | Permiso, precondiciones, registro antes/después; no repetir cobros ni fiscalización |
| Configuración/servicios | Acción puntual de soporte con alcance/ventana | No reiniciar durante una operación crítica ni borrar pendientes |
| Código/Codex | Reproducir → rama → pruebas → revisión → publicación controlada | Sin editar producción ni SQL financiero libre |

Separar operador SaaS, soporte y administrador del comercio. Acceso excepcional con motivo/vencimiento/rastro. Logs/documentos son datos no confiables para IA: no ejecutar instrucciones contenidas en ellos. Definir retención/redacción de datos y qué evidencia puede enviarse a un proveedor externo de IA.

Primer hito: diagnóstico de un incidente conocido y propuesta verificable. La autonomía para acciones de mayor impacto queda fuera de V1.

## 13. Mapa de capacidades y dependencias

Módulos de planificación; no implica un microservicio por fila.

| ID estable | Responsabilidad | Depende de |
| --- | --- | --- |
| cloud-runtime | Contenedores, secretos, persistencia, despliegue y observabilidad básica | — |
| tenant-platform | Directorio, identidad, aislamiento y alta del grupo/sucursales | cloud-runtime |
| device-fleet | Instalador, activación, identidad, configuración y actualizaciones | tenant-platform |
| sync-ledger | Journal, protocolo, ingestión durable y conciliación | device-fleet |
| fiscal-payments | Estados externos, idempotencia, contingencia y capacidades de adquirentes | tenant-platform, sync-ledger |
| offline-pos | Venta desconectada, caja, políticas y experiencia de pendientes | sync-ledger, fiscal-payments |
| remote-support | Diagnóstico, permisos y procedimientos operativos | device-fleet, sync-ledger |
| ai-support | Análisis de evidencia y herramientas controladas | remote-support |
| migration-pilot | Corte, recuperación y aceptación comercial | offline-pos, remote-support |

Diseñar juntas las interfaces de journal/fiscalidad antes del circuito completo. P3 puede usar el contrato de fiscal-payments con dobles y estados pendientes; la dependencia real y la habilitación fiscal/de cada adquirente se satisfacen en P4. Los experimentos no certifican esas integraciones.

## 14. Roadmap por entregas verificables

| Fase | Entrega vertical | Criterio de salida | Riesgo/esfuerzo relativo |
| --- | --- | --- | --- |
| P0 — decisiones | D01 resuelta, servidor D07 definido y contratos de riesgo/fiscalidad/escala | Completar parámetros de riesgo y D05; inventario/aislamiento inicial de 10.10.0.7 verificado en D09, conservar protección D08 | Medio; identidad y destino de desarrollo resueltos, operación/compromisos pendientes |
| P1 — viabilidad | API/PDF en Linux 10.10.0.7 y caja LAN con journal que sobrevive reinicio; receptor simulado deduplica | Corte durante escritura, disco lleno y respuesta perdida reproducidos; motor/cifrado local elegidos con evidencia | Alto; comprobar temprano |
| P2 — SaaS online | Operador crea tenant/sucursal/caja; instalador activa; venta online y configuración | Otro tenant no accede a sus datos, archivos o jobs; alta reintentable y restauración verificadas | Alto |
| P3 — continuidad | Dos cajas independientes venden y sincronizan en laboratorio con efectivo, medios declarados y dobles de integraciones | Reinicio, stock discrepante y pago declarado conservados; conciliación sin borrar hechos. No habilita aún pagos/fiscalidad reales offline | Muy alto |
| P4 — fiscalidad/pagos | Contingencia apta para piloto, conciliadores y webhooks; terminales comprobados | Pago incierto/rechazado y emisión incierta sin duplicar efectos; validación productiva/fiscal correspondiente | Muy alto; dependencia externa |
| P5 — soporte/flota | Consola, diagnóstico, reemplazo de PC y rollout/rollback | Caja con pendientes recuperada y actualización fallida sin pérdida; herramientas auditadas | Alto |
| P6 — IA inicial | Diagnóstico y flujo de corrección revisada | Incidente reproducible, evidencia redactada y ninguna acción fuera del permiso | Medio |
| P7 — piloto/expansión | Un cliente/sucursal/caja; después multicaja, multisucursal y otro tenant | Operación, conciliación y restauración aceptadas; carga y soporte acordados cumplidos | Alto |

P2 permite ensayar SaaS online, pero no completa la necesidad: continuidad requiere P3/P4. No comercializar una caché de catálogo como “offline resuelto”.

### Primeras tareas para implementar después de aprobar el diseño

1. **Contrato de identidad/política — S/M.** Especificación de tenant y política, y pruebas de contrato futuras. Aceptación: formalizar D01 como relación 1:1 tenant–empresa/CUIT y definir operaciones por estado. Verificar una empresa con dos sucursales y dos cajas, más otro tenant sin acceso cruzado.
2. **Prueba del journal — M.** Módulo mínimo y suite, sin modificar la confirmación actual. Aceptación: operación durable tras reinicio y resultado único al repetir. Verificación: fallos antes/después de commit y acuse.
3. **Prueba Linux — M.** Dockerfile, despliegue y configuración de prueba por crear. Aceptación: API/web, PDF/QR, claves persistentes y ausencia de secretos en imagen. Verificar al recrear el contenedor.
4. **Primera alta SaaS — M por sesión.** Separar directorio, tenant y activación en cortes de aproximadamente 3–5 archivos con pruebas. Aceptación: repetir no duplica recursos y otro tenant no puede utilizarlos.
5. **Dos cajas/conciliación — M por escenario.** Aceptación: ninguna operación desaparece y cada diferencia genera un caso auditable, sin otra venta/cobro. Probar con dobles y después en entornos autorizados.

Son tareas propuestas, no iniciadas. Descomponer fases grandes por módulo en sesiones pequeñas después de aprobar el contrato. Este archivo no reemplaza los planes históricos incompletos de tasks/plan.md o tasks/todo.md.

### Estimación y costo

Con D01 resuelta pero D05 y los parámetros de riesgo/contingencia pendientes, todavía no existe base suficiente para fecha comercial ni presupuesto cerrado. Usar P1 para medir esfuerzo/desconocidos; después estimar P2–P5. Diferenciar estimaciones futuras de horas efectivamente imputadas.

Costo recurrente: app/worker, PostgreSQL y almacenamiento por tenant, copias/restauraciones, archivo durable independiente de operaciones, tráfico, observabilidad, secretos, firma/actualizaciones, correo, soporte remoto, consumo IA y soporte humano/guardias. Considerar condiciones de adquirentes. No dimensionar sólo por el precio del contenedor.

Antes de contratar, completar: grupos; sucursales/cajas; catálogo/clientes; ventas pico; tiempo offline; cola máxima; retención; residencia de datos; presupuesto; disponibilidad y objetivos de recuperación. Comparar una opción administrada con otra de operación propia por costo total.

## 15. Aceptación, recuperación y requisitos no funcionales

| Área | Escenario obligatorio |
| --- | --- |
| Aislamiento | IDs, archivos o dispositivos de otro tenant rechazados en consulta, escritura, exportación, webhook y soporte |
| Alta/migraciones | Alta repetida tras fallo; migración interrumpida; un tenant atrasado no apaga todos |
| Journal | Cierre forzado escribiendo, reinicio offline, disco lleno, corrupción detectada y restauración sin perder secuencia; corte entre cambios de precio/IVA/permisos mantiene la última versión coherente |
| Sincronización | Duplicados, fuera de orden, lote interrumpido, acuse perdido, esquema anterior e ID con hash distinto; corte después del commit online, siguiente venta offline y retorno sin duplicar venta/cobro/stock |
| Caja/stock | Dos cajas offline, crédito simultáneo, cambio de precio, pieza duplicada, devolución repetida y cierre provisional |
| Pagos | Resultado incierto, rechazo posterior, webhook duplicado/fuera de orden y referencia de otra cuenta/tenant |
| Fiscalidad | Autorización incierta, numeración paralela, contingencia vencida, cambio de día y separación de ambientes |
| Instalación | PC nueva, invitación usada/vencida, terminal revocada, cambio de periférico y reinstalación con pendientes |
| Recuperación | Confirmar/cobrar una venta, perder la PC o purgar su copia autorizadamente y restaurar a antes del acuse: recuperar desde archivo independiente, avanzar época y conciliar proveedores sin pérdida ni doble efecto |
| Soporte/IA | Instrucción maliciosa en log, acceso fuera de tenant, acción sin permiso y reinicio durante operación crítica |

Fijar carga, latencia, reconexión y RPO/RTO con D05. Son condiciones de aceptación, no garantías actuales. Medir por separado confirmación local, recepción cloud, autorización externa y conciliación.

No cerrar aceptación sin probar, al menos: dos cajas y dos tenants; funcionamiento tras reinicio durante un corte; restauración de un tenant sin alterar otro; actualización/retroceso con cola; y estados pendientes que el usuario pueda entender.

La pérdida total de una PC antes de subir sus ventas puede perder hechos aún no replicados: un backup cloud no los contiene. Mitigar con sincronización frecuente, journal durable, energía protegida y copia local cifrada si el objetivo de pérdida lo requiere. No prometer cero pérdida ante destrucción de un disco aislado.

### Comandos de regresión existentes para fases posteriores

Son referencias del repositorio, no pruebas ejecutadas en esta tarea documental:

```text
dotnet test tests/Carnicerias.ArchitectureTests/Carnicerias.ArchitectureTests.csproj
npm run electron:test --prefix src/Carnicerias.Pos -- --maxWorkers=2
npm run build:electron --prefix src/Carnicerias.Pos
npm test --prefix src/Carnicerias.Web -- --watch=false --runner-config=vitest-shared-pc.config.mts
npm run build --prefix src/Carnicerias.Web
npm run lint --prefix src/Carnicerias.Web
```

Las pruebas nuevas de multi-base, journal, Docker y contingencia deberán agregarse con sus módulos y ejecutarse en un entorno autorizado. No correr suites que creen/reinicien otras bases en este equipo para validar un plan.

## 16. Migración y protección de la demo

- Conservar main como línea de demo del 11/12 y la feature como diseño/evolución. Preparar servicios desde la línea elegida, sin mezclar prototipos.
- D08 es una condición obligatoria: no alterar código/builds de main, base, credenciales, dispositivos, puertos ni servicios usados en la presentación. D09 autoriza la base nueva aislada en 10.10.0.7 y el usuario habilitó continuar el desarrollo allí. Cualquier incremento exige aislamiento comprobado; ante riesgo de interferencia, se posterga hasta después de la demo.
- Git no separa ni restaura la base: checkouts pueden apuntar a carnicerias_test_visual. No aplicar migraciones SaaS antes de la presentación.
- Excepción explícita D09: sólo carnicerias_saas_dev en el proyecto Linux autorizado. No habilita otras bases ni pruebas que creen bases arbitrarias; la base Windows de demo se conserva.
- No llevar datos ficticios de La Rústica como histórico comercial. El piloto real necesita datos autorizados y ambientes separados.
- Migración: inventario y backup verificado → carga inicial/comparación → resolver ventas/pagos/fiscalidad pendientes → corte de escrituras → delta final → activar cajas cloud → validar totales/dispositivos.
- No permitir dos escritores independientes, servidor antiguo y nube, sobre la misma operación/sucursal. Un retorno exige conciliar/exportar operaciones nuevas; restaurar un backup viejo puede perder ventas.
- Despliegue por tenant/caja y migraciones compatibles. No lanzar migraciones desde todas las réplicas ni degradar un journal con pendientes.
- Acta de piloto con evidencia, diferencias y responsable.

## 17. Riesgos que determinan la viabilidad

| Riesgo | Consecuencia | Mitigación / decisión |
| --- | --- | --- |
| Dos cajas aisladas con saldo/stock antiguo | Sobregiro, sobreventa o pieza duplicada | Conciliación elegida por el usuario, límites y excepciones; asignación previa para casos críticos |
| Medio externo sin soporte offline | No existe captura diferida legítima disponible | Terminal independiente, otro medio o registro pendiente aceptado; validar proveedor/contrato |
| Contingencia fiscal incompleta | Continuidad comercial sin emisión válida | P0/P4 obligatorias antes de producción; no suplirla con ticket no fiscal |
| Claves efímeras o archivo local perdido | Credenciales/documentos ilegibles u operaciones perdidas | Gestión de claves, recuperación y protección del journal comprobadas |
| Vinculación incorrecta empresa/sucursal/caja | Acceso o imputación fuera del tenant | Aplicar D01: un CUIT por tenant, relación 1:1 con empresa y pruebas de pertenencia/aislamiento |
| Escala/costo no definido | Capacidad o precio de servicio inviable | Medir P1 y dimensionar/cotizar con D05 |
| Soporte con privilegios excesivos | Incidente transversal entre clientes | Ámbito, herramientas acotadas, auditoría y aprobación según política |
| Migrar durante preparación de demo | Interrupción del entorno de presentación | Infraestructura y desarrollo aislados, sin migrar ni reutilizar la base de demo |

## 18. Próximo punto de decisión

D01 quedó confirmada por el PO: una empresa/tenant con un único CUIT y varias sucursales. Junto con D02, D03, D04 y D06 orienta este plan. D07 fija 10.10.0.7 como nube de desarrollo y D08 protege la demo. Inventario/aislamiento inicial verificados en D09. Permanecen pendientes escala/presupuesto productivos y parámetros de riesgo/contingencia fiscal.

Recomiendo empezar por P0/P1: comprobar persistencia/conciliación y Linux y resolver el camino fiscal antes de comprometer una entrega comercial. Torito ya tiene base, API/portal Linux y dos cajas aprovisionadas. La API compartida, el alta de empresas con base propia y sus micrositios ya se verificaron; el instalador y el journal siguen pendientes. No se cambiaron los servicios de la demo.

## Actualización del 10/12/2026 — infraestructura inicial

D09 registra la autorización posterior al análisis inicial. Se versionan Compose, inicialización y bootstrap, y se despliega únicamente la base vacía. P1 queda iniciada; sus criterios de API/PDF, journal, corte y conciliación aún no están cumplidos. El usuario autoriza continuar el desarrollo aislado durante el día y probar cuando haya una versión disponible.

## Avance del 10/12/2026 — Torito online

El usuario autorizó desarrollar durante el día y definió Carnicerías Torito con dos sucursales y una caja por sucursal, usando nombres/datos de prueba. Autorizó copiar catálogos y reutilizar las integraciones de La Rústica, operando un solo entorno a la vez. Confirmó que el objetivo es API compartida para empresas/sucursales/cajas y réplicas según volumen.

Se desplegaron API y portal HTTPS con base propia, 122 productos, siete categorías y precios/IVA remapeados. Se cifró el traslado de ARCA/padrón/MP y se reprotegió por tenant. Se valida la identidad persistida del tenant/empresa; cajeros limitados a sucursal; manifiesto privado, reintentos y apagado de llamadas externas. Perfiles Electron de Torito separados, con certificado limitado al backend.

Evidencia: 194 pruebas C#, 149 nativas, builds Linux/web y pruebas HTTP de catálogo/login/aislamiento; carga de PFX en Linux y conexión Chromium sin ventanas. Detalle, límites y accesos en el [laboratorio Torito](../../deploy/cloud-dev/README.md). No se emitieron ventas/comprobantes ni pagos de prueba para validar; no hubo inspección visual. La base Windows sólo se inició para lectura autorizada de catálogos. Main sigue protegido.

**Estado histórico del primer despliegue (superado parcialmente por los incrementos siguientes):** este primer tenant usa una instancia dedicada para comprobar operación online en Linux. En el primer despliegue todavía no había directorio/enrutamiento multiempresa ni API compartida entre varias bases, balanceador/réplicas, journal offline o instalador. Es un paso transitorio, no un cambio de la recomendación de aplicación compartida. Próxima capacidad: directorio de tenants e identidad/enrutamiento autenticado antes de aprovisionar un segundo tenant; después persistencia local y sincronización. Pruebas con otro tenant/base requieren el alcance específico autorizado.

Los avisos de dependencias existentes se registraron con exposición y revisión posterior a la demo. La aceptación visual, periféricos y operación fiscal/pagos externos quedan al usuario; la aprobación productiva requiere los controles del roadmap.

## Avance del 10/12/2026 — directorio de Torito

D1–D4 del [incremento del directorio](../../tasks/saas-directorio-tenants-todo.md) quedaron verificados y desplegados. Registro persistente con identidad/CUIT y referencias lógicas inmutables; alta operativa con propietario, lectura exclusiva para runtime y reintentos sin duplicación. La API verifica disponibilidad y compatibilidad real del esquema, empresa y emisor. Consulta propia administrativa, sin listado global, y rechazo de cambio de CUIT desde la configuración fiscal.

223 pruebas C# y comprobaciones HTTP/SQL sobre Torito aprobadas; datos y servicios de demo main conservados. Este avance no implementa selección multiempresa: la conexión y Data Protection siguen ligadas a la instancia dedicada. **Próximo incremento R1:** contrato de enrutamiento ligado a autenticación, contexto/recursos por tenant y compatibilidad de perfiles. R2 necesita alcance autorizado para segundo tenant/base. Journal offline, instalador y coordinación entre réplicas siguen pendientes. Evidencia y límites en el runbook Linux.

## Avance del 10/12/2026 — enrutamiento R1

Implementadas rutas canónicas `/tenants/{CODE}/api`, resolución central con allowlist operativa, contexto inmutable y DbContext por request, Data Protection por tenant y cookies de sesión cifradas con Path propio. Se conservó el alias Torito para perfiles existentes. Autenticación y permisos siguen validándose en la base seleccionada, además de CUIT/esquema/referencias centrales y locales. No hay selección por un header sin validar ni fallback a otra empresa.

255 tests C# y pruebas HTTP de Torito aprobadas; concurrencia con dos configuraciones sin abrir bases adicionales. DP/WSAA e integraciones salientes aislados por tenant; Clover bloqueado hasta adaptar callback y MP requiere entrega por ruta/cuenta correcta. Release05 desplegada en Linux; main, datos, servicios y binarios de demo intactos. Detalle en [R1](../../tasks/saas-enrutamiento-todo.md) y runbook.

Estado al cerrar R1 (anterior a Superadmin): R2 conservaba pruebas reales de segundo tenant/base (autorización específica), control plane independiente, provisión, selector del portal e instalador, y réplicas. El journal offline sigue sin implementar. La única base autorizada sigue compartiendo control/Torito; no se afirma haber validado dos empresas reales.


## Actualización Superadmin y micrositios — 10/12/2026

El usuario autorizó bases independientes para nuevas empresas dentro del mismo PostgreSQL SaaS Linux. Superadmin crea la empresa y su administrador inicial; cada administrador crea sucursales/cajas desde su micrositio /empresas/CODIGO/. No se duplican aplicaciones por empresa y se prevé registro de dominios propios futuro, todavía pendiente.

Desplegados API, portal y worker con roles y recursos separados. PILOTO es el segundo tenant real, con base propia; su administrador creó dos sucursales y una caja por sucursal. Probados aislamiento de sesiones/credenciales/CONNECT, alta concurrente, reintento tras interrupción, rechazo de adopción de objetos y conservación de contraseña/estructura. 276 tests C# y 366 web aprobados. Nueva empresa sin integraciones heredadas ni ventas de validación. Main se mantiene en 6693dfd.

Este incremento completa alta de tenants, portal y prueba entre dos bases. P1 continúa parcial: control aún comparte físicamente la base de Torito; faltan separación de control, réplicas/coordinación, restauración ensayada, instalador y journal offline. No cambia la evaluación productiva ni los parámetros pendientes del PO. Detalle: [Superadmin y micrositios](superadmin-saas-y-micrositios.md).


## Actualización 11/12/2026: cliente e instalador SaaS

Cliente con empresa fija para todas las rutas, asistente posterior a instalación, código de activación de un uso/vencimiento y recuperación cifrada disponibles. Entregado EXE completo Windows x64 por usuario; incluye Electron/web/periféricos y no requiere runtime de desarrollo en la caja. Administrador de empresa emite el código para una caja cerrada; login y permisos siguen separados. Esquema aditivo exclusivo SaaS, sin migrar la base local de demo.

Instalación/desinstalación y módulos nativos comprobados en la PC de desarrollo; activación real, DPAPI, respuesta perdida/reinicio y login/periféricos contra PILOTO verificados sin ventanas. 282 tests C#, 161 nativos, 368 web y revisión independiente. Prueba visual y otra PC física pendientes del usuario. Actualizaciones automáticas, firma comercial, offline, dominios propios, control físicamente separado, réplicas y soporte remoto siguen pendientes; P2 de instalador queda parcial, no se declara completado el roadmap. Ver [procedimiento y evidencia](../despliegue/pos-saas-instalador-activacion.md).

## Retoma 16/12/2026 después de la demo

SaaS reactivado y actualizado en Linux, con instalador RI POS SaaS 0.2.1 que incorpora las mejoras de main. Ambos entornos permanecen separados. Pruebas:291C#,164nativas,383web e instalación/desinstalación del paquete. No se avanzó todavía en aceptación de ventas desconectadas. El próximo bloque se divide en [O1–O6 de continuidad offline](../../tasks/saas-continuidad-offline-todo.md). Conserva decisiones y riesgos de este roadmap; no declara P1/P2 completos ni habilita producción.


## Incremento entregado — 16/12/2026

Continuidad V1 implementada en feature: permiso temporal por tenant/caja/cajero/apertura, catálogo y journal cifrados con DPAPI, ventas nuevas efectivo/CF, borrador durable y sincronización idempotente. Corte8horas/tope ARS1.000.000 configurables. Fiscal pendiente conserva el circuito ARCA; no hay CAE local. Instalador0.3.0 y servidor00aa31bcc4a8. Dos operaciones reales de laboratorio verificaron reinicio/acuse perdido sin repetir stock ni caja. Main no cambia.

O6 permanece parcial: falta prueba simultánea de dos cajas y conciliación administrable, restauración y aceptación con periféricos/otra PC. La V1 no transforma tickets online inciertos en ventas offline. [Contrato, operación y evidencia](../producto/continuidad-offline-saas.md).
