# Documentación del POS Carnicerías

Revisión: **09/12/2026** · demo prevista: **viernes 11/12/2026** · proyecto: `C:\Proyectos\Carnicerias` · rama revisada: `feature/ui-v2`, base `0a73a73` más cambios locales previos. Esta instalación es de laboratorio y contiene datos ficticios.

**Actualización SaaS del 10/12/2026:** roadmap, Torito online, directorio y enrutamiento de API por tenant en feature/ArquitecturaNubeSASS. Superadmin, provisión con base independiente y micrositios por empresa implementados y verificados con Torito/PILOTO; instalador Windows con activación disponible desde el 11/12; offline pendiente. La arquitectura operativa y la demo de main mantienen su alcance actual.

## Por dónde empezar

| Necesidad | Documento de referencia |
| --- | --- |
| Preparar slides con las funciones disponibles | [Resumen para slides](producto/resumen-para-slides-demo-2026-12-11.md) |
| Consultar pendientes priorizados | [Backlog vigente](producto/backlog-vigente-2026-12-09.md) |
| Reimprimir facturas, tickets y NC | [Guía de reimpresión](producto/reimpresion-comprobantes.md) |
| Preparar la primera demo a un posible cliente | [Guía y pendientes de demo](producto/demo-cliente-2026-12-11.md) |
| Operar caja y administración | [Manual de usuarios](manual-usuarios/README.md) |
| Catálogo polirrubro de La Rústica: 83 altas, EAN, PLU y fuentes | [Catálogo cargado el 07/12](producto/catalogo-demo-rustica.md) |
| Comparar fotos del posible cliente con el catálogo | [Relevamiento Mercado de Carnes](producto/relevamiento-fotos-cliente-2026-12-07.md) |
| Ampliación por fotos del cliente: 13 altas, 120 activos | [Detalle y fuentes](producto/ampliacion-catalogo-fotos-2026-12-07.md) |
| Revisar funciones implementadas y límites | [Inventario funcional](producto/inventario-funcional-pos-2026-11-16.md) — corte original y revisión posterior identificados |
| Arrancar esta instalación sin reprovisionar | [Comandos locales](despliegue/comandos-arranque-local.md) y [comprobación de arranque](despliegue/check-arranque-local.md) |
| Configurar empresa, marca y logos de pantalla e impresión | [Datos de empresa y logos](producto/datos-empresa-y-logos.md) |
| Revisar clientes, contacto y actualización desde ARCA | [Clientes y facturación](producto/clientes-datos-arca-y-contacto.md) |
| Revisar IVA asignado por producto y excepciones provisorias | [IVA de La Rústica](producto/iva-productos-rustica-2026-12-07.md) |
| Revisar código visible, PLU y compatibilidad de balanza | [Codificación de La Rústica](producto/codificacion-productos-balanzas.md) |
| Usar balanza virtual, PLU y Leer QR | [Integración de laboratorio](desarrollo/integracion-balanzas-kretz-laboratorio.md) |
| Consultar arquitectura y fronteras | [Arquitectura](arquitectura/arquitectura-solucion-estado-actual.md) y [anexo técnico](arquitectura/anexo-tecnico-metodologia-conectividad-seguridad.md) |
| Planificar SaaS en nube, operación offline y soporte remoto | [Roadmap de arquitectura SaaS](arquitectura/roadmap-saas-nube-y-continuidad.md) — plan del 10/12; Torito/PILOTO y administración por empresa online; continuidad offline pendiente |
| Probar Torito SaaS y revisar acceso, despliegue y evidencia | [Laboratorio Linux](../deploy/cloud-dev/README.md) |
| Revisar el directorio y enrutamiento SaaS implementados | [Directorio](../tasks/saas-directorio-tenants-todo.md) y [rutas/aislamiento R1](../tasks/saas-enrutamiento-todo.md) |
| Crear empresas SaaS y administrar su micrositio | [Superadmin y micrositios](arquitectura/superadmin-saas-y-micrositios.md) |
| Instalar una caja nueva y conectarla al SaaS | [Instalador y activación](despliegue/pos-saas-instalador-activacion.md) |
| Registrar trabajo por petición | [Registro de tiempo](desarrollo/registro-tiempo.md) |
| Saber qué se revisó en diciembre | [Revisión documental](desarrollo/revision-documental-2026-12-07.md) |

## Clasificación y vigencia

| Grupo | Uso y estado |
| --- | --- |
| `manual-usuarios/` | Procedimientos para operadores. Revisados en los puntos indicados el 07/12; faltan ensayo y capturas actuales del usuario antes de entregar al cliente. |
| `producto/` | Inventario funcional y preparación de demo; cada documento declara fecha y evidencia. |
| `despliegue/` | Guías de operación e instalación. Los comandos locales corresponden a esta computadora; el workshop físico de varias PC sigue pendiente. |
| `arquitectura/` y `decisiones/` | Diseño implementado, topología objetivo y decisiones con su fecha. La revisión parcial no convierte todo un documento antiguo en validación nueva. |
| `desarrollo/` | Contratos recientes, decisiones del PO, aceptación I24 y registro continuo. Las cantidades y resultados fechados son evidencia histórica. |
| [`historico/`](historico/README.md) | Informes de avances, pruebas, migraciones y preflight de noviembre. Conservan trazabilidad; no sirven como instrucciones de arranque ni prueba de estado actual. |
| `tasks/` en la raíz | Planes y listas por módulo, con mezcla de hitos y pendientes. Los planes generales antiguos están señalados como históricos; una casilla abierta requiere contraste con el código. |
| `SPEC-*.md` y `CAPABILITY-MAP*.md` en la raíz | Contratos de capacidades y alcance. Una especificación aprobada no demuestra implementación o aceptación. |
| `PLan Revsion 112026/` | Backlog, decisiones y evidencia del plan de noviembre. El plan ajustado y la matriz de brechas se interpretan junto con las decisiones posteriores; no reabrir tareas automáticamente. |
| `Documentos/`, `FormatosclienteReales/` y `UI2/` | Material de origen y referencias del cliente/diseño. No son el manual ni inventario operativo. |
| `licencias/` | Avisos de terceros; conservar al distribuir artefactos que los requieran. |

## Referencias reemplazadas

- Las frases que todavía afirmaban que no había arqueo de cierre, alta de administradores, asignación de dispositivos o recepción documentada fueron corregidas donde se identificaron en el README, manual e inventario.
- La antigua instrucción de pulsar Leer balanza fue reemplazada por lectura automática. La venta por kilo ya no pide piezas físicas opcionales.
- Los primeros planes de `tasks/plan.md`, `tasks/todo.md`, `tasks/pos-todo.md`, `tasks/pos-checkout-plan.md` y `tasks/admin-plan.md` se conservan identificados como planificación histórica; sus textos anteriores no anulan cambios posteriores.
- Los resultados del piloto I24 continúan abiertos para aceptación operativa; no se sustituyeron por los conteos de pruebas del simulador del 17/11.

## Cómo mantener la documentación

Actualizar el procedimiento afectado junto con cada cambio funcional. Registrar fecha, fuente y qué se comprobó, separando lectura de código, prueba automatizada y validación del usuario. Al archivar un documento, conservar contenido y fecha, reparar enlaces y señalar su reemplazo o su valor histórico. Una nueva revisión no autoriza borrar evidencia ni cerrar pendientes sin verificarlos.

En esta computadora compartida, la validación de ventanas queda a cargo del usuario hasta contar con una máquina dedicada para agentes, salvo que pida expresamente una revisión de interfaz. Cada petición, incluso consultas y documentación, se imputa en el registro de tiempo sin duplicar tramos ni contar esperas entre mensajes.
