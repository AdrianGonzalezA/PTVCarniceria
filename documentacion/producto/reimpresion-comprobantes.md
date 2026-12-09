# Comprobantes y reimpresión

Actualización 09/12/2026. Desarrollo disponible con pruebas técnicas; ensayo visual del usuario pendiente.

En Administración → Negocio → Comprobantes y reimpresión se consultan tickets, facturas y notas de crédito de la empresa activa. Requiere permiso de administrar organización; no requiere una caja abierta. Filtrar por tipo, sucursal y fechas. Escribir nombre o CUIT del cliente (con o sin guiones), número de comprobante o «Devolución 52», por ejemplo; elegir una sugerencia debajo del campo. Las sugerencias incluyen nombre y documento del cliente. «DEV» significa devolución y se conserva como abreviatura compatible para búsquedas antiguas; su número interno es distinto del número fiscal de la NC. Sin texto se mantiene el listado paginado.

- **Ver** abre la copia en un visor dentro del portal; en Electron conserva el visor nativo.
- **Reimprimir** abre el diálogo de impresión de Chrome en el portal, o la selección de impresora nativa dentro de Electron; puede cancelarse. No utiliza el comando de emisión fiscal del controlador.
- **PDF** descarga un archivo PDF desde el portal, sin requerir que esté abierta la caja. Dentro de Electron conserva la salida nativa.

Las copias llevan la marca REIMPRESIÓN · COPIA y conservan número, fecha, CAE y datos guardados del original. No confirman otra venta, no solicitan otro CAE, no crean otra nota de crédito y no mueven dinero ni stock. Los comprobantes fiscales sin autorización o con datos históricos incompletos no pueden reimprimirse como autorizados.

Desde Devoluciones también existe Ver nota de crédito cuando la NC A/B está autorizada. El visor no confirma reintegros. Si falla, se conserva la devolución y se puede reintentar.

Los cambios nativos requieren cerrar y reabrir la ventana completa del POS, sin realizar Cierre de caja. Recargar con Ctrl+R no actualiza el visor nativo. El portal puede imprimir con las impresoras disponibles en Chrome; no necesita acceso al controlador fiscal de la caja. No utiliza comandos de emisión fiscal.

Fechas: dd/MM/yyyy y hora argentina UTC−3. Los filtros por día de esta pantalla se interpretan en Argentina. No se cambia el almacenamiento de fechas ISO de la API.

## Verificación técnica del 09/12

Se aprobaron seis pruebas HTTP de devoluciones y consulta administrativa en la base única autorizada, 136 pruebas nativas y 30 del portal central. La interfaz completa aprobó 349 pruebas; incluye clientes, devoluciones, reimpresión y el control de sugerencias. Lint y compilaciones aprobados con advertencias previas de tamaños SCSS y dependencias CommonJS. Se verificó por lectura que permanecen iguales los datos anteriores de clientes, venta, caja, stock y configuración fiscal; cero empresas temporales restantes. No se imprimió papel ni se emitieron comprobantes reales para estas pruebas.

La entrega nativa anterior requería reiniciar la ventana de Electron. Para las copias desde el portal no hace falta abrir ni reiniciar una caja: basta recargar Administración. Ensayo visual pendiente del usuario.

## Selectores de fecha del portal

Desde y Hasta muestran dd/mm/aaaa y tienen calendario en español. Por ejemplo, 09122026 se interpreta como 09/12/2026. Las fechas imposibles se señalan y bloquean la consulta/confirmación; se mantienen disponibles las acciones de cancelar o volver. El formato de Chrome/Windows no cambia esta presentación.

## Referencias visibles

Los identificadores técnicos de venta no se muestran en listados, sugerencias, copias ni nombres de PDF. Las ventas fiscales sin autorización se identifican como «Venta sin autorización fiscal», sin inventar un número de factura. Los comprobantes autorizados conservan su numeración fiscal. Para distinguir tickets sin número fiscal se muestran cliente, fecha y total. Los IDs siguen existiendo internamente para vincular y auditar las operaciones.

Si un portal de desarrollo muestra mensajes anteriores tras una actualización, comprobar el código que entrega el servicio web y reiniciarlo cuando corresponda. En esta instalación se desactivó la recarga parcial/automática y se usa sondeo de archivos para que los cambios se apliquen al recargar manualmente Administración.

## Diseño del ticket

Los tickets del portal (Ver, Reimprimir y PDF) conservan la plantilla de la venta: papel de 80 mm, tipografía Arial de 10 puntos, logo centrado, productos con cantidad/precio, pagos y total. La plantilla se comparte entre el POS y el servidor para mantener el diseño; la copia agrega la marca REIMPRESIÓN · COPIA. El PDF de ticket usa 80,01 × 297,18 mm, igual que la salida nativa. Las facturas y notas de crédito mantienen su formato A4.

Verificación adicional: 136 pruebas nativas, nueve de formato de copias y una HTTP administrativa aprobadas. Se confirmó que el servicio del portal entrega el visor para Chrome y las referencias sin identificadores técnicos. Tras una actualización, recargar con Ctrl+F5 para renovar una pestaña que quedó abierta.

La verificación del PDF comprueba también el MediaBox efectivo (226,8 × 842,4 puntos), tanto en la prueba de formato como en la consulta HTTP del ticket. Confirmación de venta y selección de devolución también omiten el ID técnico. Las horas de sugerencias, selección y listado usan UTC−3.

## Código de tipo de comprobante ARCA

La letra fiscal lleva inmediatamente debajo el texto Codigo XX, con el valor de tipo guardado en el comprobante y al menos dos dígitos: facturas A/B Codigo 01/06 y notas de crédito A/B Codigo 03/08. Aplica a los originales y copias HTML/PDF del POS y portal; las salidas de texto serial y ESC/POS incluyen la línea del código debajo del encabezado con letra. No se modifica el número, CAE, QR ni el tipo fiscal registrado. Los tickets no fiscales no muestran este código. Verificación: seis pruebas nuevas de ubicación/tipo, 142 pruebas nativas aprobadas y nueve pruebas de formato de copias.
