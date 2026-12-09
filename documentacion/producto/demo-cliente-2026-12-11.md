# Primera demo a posible cliente · 11 de diciembre de 2026

Preparación documental: **09/12/2026**. Recorrido propuesto para La Rústica / Alta Córdoba con datos ficticios. Este documento no declara aprobado el ensayo ni constituye un manual de producción. La validación en pantalla la realiza el usuario en esta computadora.

## Catálogo vigente

Consulta de solo lectura del 09/12: **120 artículos activos**. Vacuna 38, Cerdo 8, Pollos y aves 5, Congelados 8, Almacén 24, Bebidas 19 y Verdulería 18. Vacuna es la categoría inicial del perfil; los iconos identifican las siete categorías. Códigos visibles de balanza de cinco dígitos, EAN comerciales donde corresponden e IVA asignado. Los precios son referencias para demo y el stock es ficticio. Ver [catálogo](catalogo-demo-rustica.md), [ampliación](ampliacion-catalogo-fotos-2026-12-07.md) e [IVA](iva-productos-rustica-2026-12-07.md).

## Objetivo y recorrido principal

Mostrar una venta por peso y unidad, continuar otra venta en tickets separados, cobrar y consultar su impacto en caja y stock. Duración orientativa del recorrido: 20–30 minutos; ajustar al interés del cliente.

| Paso | Qué mostrar | Resultado que debe comprobar el usuario en el ensayo |
| --- | --- | --- |
| 1. Identidad y caja | Empresa, sucursal, Caja A y cajero; apertura con fondo inicial cuando corresponda. | Perfil y responsable correctos, turno disponible. No sustituir un turno abierto sin revisar sus pendientes. |
| 2. Venta común | Buscar un artículo por unidad y otro por kilo. | La unidad solo pide cantidad; el pesable recibe automáticamente el peso si hay balanza asignada. |
| 3. Balanza virtual | Simulador y botón Leer QR junto a búsqueda. | QR visible de 3 a 6 cortes distintos; carga de renglones con kilos y precios; estado Borrador guardado. |
| 4. Tickets A–D | Cambiar a otro ticket y volver al anterior una vez guardado. | Ventas separadas y detalle conservado. No consumir el mismo QR en dos borradores. |
| 5. Cierre de venta | Cliente → Comprobante → Cobro; venta de prueba en efectivo y ticket no fiscal. | Vuelto correcto, una única confirmación y resumen de venta. Registrar su identificación para consultar después. |
| 6. Control del negocio | Consultar historial, movimiento de stock y resumen del turno. | La venta aparece con sus medios; el borrador reservó stock y la confirmación produjo el egreso. |
| 7. Caja | Explicar efectivo registrado/disponible para retirar y contado/entregado del cierre. | Mostrar los conceptos. Si se decide completar un retiro de prueba, usar autorizante/PIN y verificar que no se descuente dos veces. Cerrar solo después de resolver todos los tickets y cobros pendientes. |

## Preparación técnica de esta instalación

Usar [los comandos locales](../despliegue/comandos-arranque-local.md). El perfil de la demo es `caja-rustica-a`; `npm run electron:start` abre el perfil genérico `caja-1`, que es distinto. La caja usa su bundle Electron, no el servidor Angular de Administración. Las recompilaciones se coordinan con el usuario y requieren reabrir la caja para cargar el bundle nuevo.

| Componente | Referencia | Estado registrado el 07/12 |
| --- | --- | --- |
| Base autorizada | `carnicerias_test_visual`, PostgreSQL existente en `127.0.0.1:55433` | No se crearon bases ni se modificaron datos en esta revisión. No se realizó una verificación SQL nueva. |
| API POS | `http://localhost:5197/api/health` | Respondió 200/healthy durante la apertura. Usar localhost: la comprobación con 127.0.0.1 dio hostname inválido. La salud HTTP no valida por sí sola toda la base. |
| Caja 1 de este chat | Caja A, `caja-rustica-a`, Electron | El usuario confirmó que quedó levantada. Validación posterior a su cargo. |
| Administración actual | `http://localhost:4200/admin` | No se arrancó ni validó como parte de esta revisión documental. Preparar antes del ensayo. |
| Balanza virtual | `npm run devices:start --prefix src/Carnicerias.Pos` | No se arrancó en esta petición. Lectura y QR pendientes de ensayo del usuario. |
| Central opcional | APIs 5249/5251, portal 4302 | Ambas APIs respondieron healthy. No se validó la interfaz del portal ni su conexión funcional actual. |
| Caja B opcional | `caja-rustica-b` | Dispositivo asignado según registro del 20/11; la lectura devolvió VIRTUAL_DEVICE_UNAVAILABLE. No incluir como flujo probado hasta ensayarla. |

El arranque habitual reutiliza contenedor, volumen, perfiles y credenciales existentes. No ejecutar Provision ni scripts de seed/migración para resolver un arranque normal. No copiar claves ni datos de acceso a esta guía.

## Ampliaciones si interesan al cliente

- Catálogo, precios por sucursal e importación Excel con previsualización.
- Cuenta corriente, saldo a favor y recibo interno; ensayar primero con un cliente ficticio habilitado.
- Recepción de mercadería, remitos, conteo y producción: existen flujos y evidencia técnica, pero el recorrido operativo completo del cliente sigue por aceptar.
- Portal central: consulta en vivo, separada del POS. En el laboratorio varias APIs comparten una sola base; no presentarlo como sincronización entre instalaciones independientes.

## Integraciones que requieren ensayo separado

ARCA está en homologación y sus salidas carecen de validez fiscal productiva. Mercado Pago depende de configuración y acreditación verificada de sandbox; no usar dinero real para la demo. Clover todavía no cobra desde el POS. Débito, crédito, cheque y transferencia son registros manuales, sin autorización bancaria integrada. La primera versión de devoluciones permite cantidades parciales, reintegros por medios originales, ajuste de cuenta corriente y NC de homologación. Hay pruebas automatizadas con proveedores simulados y dos NC autorizadas de homologación observadas en La Rústica. Falta completar la aceptación operativa y ensayar reintegros reales de sandbox Mercado Pago. Ver [guía de devoluciones](devoluciones-y-notas-de-credito.md).

La impresión física y el protocolo de una balanza real se prueban con el equipo concreto. El simulador no certifica compatibilidad de hardware. Ante una falla de pasarela o impresora, consultar la operación existente antes de reintentar; no duplicar la venta.

## Lista de ensayo previa al viernes

- [ ] Usuario confirma alcance final de la presentación y computadora/periféricos a usar.
- [ ] Administración, caja y simulador arrancan con los perfiles correctos; QR visible y peso recibido.
- [ ] Artículos elegidos tienen precio vigente y disponibilidad; revisar los cuatro tickets previos sin borrarlos automáticamente.
- [ ] Completar una venta ficticia del recorrido principal y anotar su identificador, medio y total; comprobarla en historial y stock.
- [ ] Comprobar cambio A–B–A y cierre de caja con contado/entregado, incluyendo la explicación del fondo siguiente.
- [ ] Comprobar descarga del PDF actual y la impresora concreta si se incluirá papel.
- [ ] Ensayar por separado cada ampliación que vaya a mostrarse; retirar del recorrido lo que siga pendiente o presentarlo como tal.
- [ ] Registrar fecha, caja, resultado, incidencia y evidencia del ensayo en la tabla siguiente. El registro técnico I24 conserva los demás pendientes.

| Fecha/hora | Caso | Caja | Resultado | Referencia de operación o incidencia |
| --- | --- | --- | --- | --- |
| Pendiente | Ensayo del recorrido principal | Caja A | A cargo del usuario | Sin operación nueva registrada por esta revisión |

## Contingencias del recorrido

Si el simulador falla, omitir el pesaje automático/QR hasta recuperarlo; puede mostrarse una venta por unidad ya ensayada. Si la impresora falla, mostrar la venta confirmada y el PDF, sin repetir el cobro. Si falla ARCA o Mercado Pago, conservar el estado pendiente y usar otro ticket para el recorrido no fiscal previamente preparado, sin recobrar una operación incierta. Ante caída de API o LAN, el POS no promete guardar/cobrar sin conexión: recuperar el servicio antes de continuar.

## Ampliaciones del 09/12 para el recorrido

- Empresa y logos personalizados de pantalla/comprobante, en Organización; logo impreso dentro del encabezado del emisor.
- Cliente con CUIT primero y foco inicial en Comprobante; contacto editable y consulta de padrón, actualización de ficha y carga manual cuando no hay datos. Consumidor final puede pedir copia por email; la entrega automática por correo sigue pendiente.
- Devoluciones desde el menú superior: selección parcial/total, motivo, reposición optativa, NC y reintegros separados. Una NC autorizada no prueba por sí sola entrega de efectivo.
- Visor de factura/ticket/NC dentro de Electron. La versión nueva requiere reiniciar la ventana completa para cargar el visor nativo; Ctrl+R no alcanza para cambios nativos. No hacer Cierre de caja para reiniciar una ventana.
- Administración → Negocio → Comprobantes y reimpresión: consultar originales y NC, ver copia, imprimir por el sistema y guardar PDF. No requiere apertura de caja. Conserva numeración fiscal y no genera otra venta/NC.
- Búsquedas con sugerencias desplegables en el mismo campo. Las grillas se conservan para listados e informes; fechas mostradas en español argentino, día/mes/año y horario UTC−3.

Estado: desarrollo y pruebas técnicas; validación visual a cargo del usuario. Las referencias de procesos y salud de la tabla del 07/12 son históricas, no una comprobación nueva de disponibilidad.

Material para preparar la presentación: [resumen para slides](resumen-para-slides-demo-2026-12-11.md) y [backlog vigente](backlog-vigente-2026-12-09.md).
