# Devoluciones y notas de crédito

Primera versión de laboratorio: 07/12/2026, La Rústica. La venta original queda intacta. No abrir Caja 1 hasta que el usuario lo solicite.

## Uso desde la caja

1. Abrir el menú superior y elegir **Devoluciones / Notas de crédito**. Requiere el permiso Registrar devoluciones, notas de crédito y reintegros de ventas y una caja abierta para efectuar cambios. El administrador dispone del permiso y el cajero de La Rústica fue habilitado el 09/12/2026 con autorización explícita del usuario. Se configura desde Usuarios → Funciones por rol.
2. Buscar la compra por nombre, documento o número de comprobante, con fechas opcionales. Seleccionar la venta y las cantidades a devolver. Se descuentan también las cantidades reservadas por devoluciones pendientes.
3. Indicar el motivo. **Reponer stock** comienza desmarcado: marcarlo solamente si la mercadería realmente vuelve a estar disponible para vender. Las piezas trazables exigen devolución íntegra y validación del último movimiento de venta.
4. Calcular y revisar el total, que conserva precio, descuento e IVA originales. Distribuirlo entre los medios de pago originales y la cuenta corriente, sin superar sus saldos. Registrar la devolución.
5. Si la venta era fiscal, autorizar primero la **nota de crédito de homologación** asociada al comprobante original. Una respuesta incierta queda pendiente de conciliación; no duplicar la operación. El comprobante original debe estar previamente autorizado.
6. Confirmar cada reintegro: efectivo solo después de entregarlo; tarjeta, transferencia o cheque requieren constancia de la gestión externa. Mercado Pago solicita o consulta el reintegro original y exige confirmación del proveedor; una orden que informa refunded no alcanza si ese reintegro sigue processing.
7. **Finalizar devolución** aplica una sola vez la reposición seleccionada y el ajuste de cuenta corriente. Primero reduce deuda pendiente de esa compra; si ya estaba pagada, recupera saldo a favor utilizable en otra compra.

Las devoluciones recientes permiten retomar una operación guardada. Para solicitudes antiguas, buscar la venta original y recorrer sus devoluciones por páginas. Una solicitud con respuesta desconocida conserva su identificador para reintentar sin duplicar. Solo se puede descartar una devolución sin comprobante activo ni reintegros iniciados. Caja no permite cerrar mientras tenga reintegros electrónicos en procesamiento o con resultado incierto.

## Informes

Los reintegros confirmados descuentan efectivo o el medio correspondiente en caja. El Libro IVA registra las NC con signo negativo y conserva el original. El estado de cuenta muestra los ajustes por devolución. El resumen de la devolución informa los artículos, importes, reintegros y número/CAE de la NC.

## Validación y límites de esta entrega

- 158 pruebas de arquitectura y cálculo; 336 pruebas de interfaz aprobadas. Lint aprobado. Compilaciones web y API aprobadas; web conserva advertencias previas de estilos y módulos CommonJS.
- Cinco pruebas HTTP sobre empresas ficticias temporales dentro de la única base autorizada verificaron pagos mixtos, límites simultáneos, stock idempotente, deuda/saldo a favor, NC, Libro IVA y reventa de una pieza completamente repuesta sin doble reserva. Todas las empresas de prueba fueron retiradas. Los datos existentes de facturación, clientes, ventas, caja y stock conservaron sus huellas.
- Migraciones aditivas AddSaleReturns, AddSaleReturnSettlement, AddSaleReturnRecovery y AllowPieceSaleReturnEvents aplicadas con respaldo previo verificado de 1.195.895 bytes. Evidencia local en .local-backups/sale-returns-migration-verification-20261207.json; el respaldo no se publica en Git.
- ARCA y Mercado Pago se verificaron mediante respuestas controladas en pruebas. No se emitieron NC reales ni se efectuaron reintegros externos. Falta probar credenciales/servicios reales de homologación y el proveedor configurado antes de una demo de ese tramo.
- La NC A/B autorizada puede abrirse dentro del POS con **Ver nota de crédito**, sin buscar archivos en Descargas. Muestra logo, receptor, artículos, impuestos, motivo, factura asociada, número, CAE y QR. Es una consulta del comprobante guardado: no vuelve a emitirlo ni confirma dinero. Descarga PDF, impresión y envío de correo de la NC siguen pendientes; no representa una salida fiscal productiva.
- Una respuesta incierta de ARCA o un reintegro fallido/indeterminado del proveedor puede requerir conciliación técnica. El fallo definitivo conserva la referencia y permite cerrar caja, sin contabilizar una devolución de dinero. Las cobranzas vinculadas a saldo a favor por devolución no pueden anularse ni reasignarse hasta conciliación. No hay todavía pantalla de conciliación manual ni sustitución automática por otro medio. La protección ante repetición fuera de la ventana de idempotencia bloquea el reenvío.

Diseño: [SPEC-sale-returns](../../SPEC-sale-returns.md). Fuentes oficiales: [WSFEv1 ARCA](https://www.arca.gob.ar/fe/ayuda/documentos/wsfev1-RG-4291.pdf), [devoluciones QR Mercado Pago](https://www.mercadopago.com.ar/developers/es/reference/in-person-payments/qr-code/orders/refund-order/post).

## Aviso sobre el comprobante original y corrección del 09/12/2026

El aviso de comprobante original significa que la compra está marcada como fiscal, pero la aplicación no conserva una autorización con número y CAE para asociar la NC. Consultar o completar la emisión original; no cambiar artificialmente la venta a ticket interno ni inventar una autorización para superar el bloqueo. Si la emisión tuvo respuesta incierta, conciliar primero su resultado. La venta 781969a9 del 30/10/2026 usada en esta prueba no tenía intentos de emisión guardados. Una nueva prueba fiscal debe partir de una venta con CAE autorizado.

Se corrigió la distribución sugerida de reintegros: el formato argentino con separadores de miles se limita a la presentación; el cálculo conserva valores sin agrupación. Esto evita ignorar importes como 50.000,00 y cantidades como 1.350,000. Se mantiene la exigencia del motivo de al menos cinco caracteres y del comprobante fiscal original autorizado.

## Vista de NC y finalización con varios artículos — 09/12/2026

Se agregó la consulta protegida de la NC autorizada y su vista dentro de Electron. Puede abrirse antes de finalizar la devolución o posteriormente al retomarla. El visor valida autorización, importes y clase del comprobante asociado. El dinero se informa por separado: la NC no acredita el reintegro.

Se corrigió la finalización con reposición de varios productos: cada movimiento de inventario conserva un identificador distinto y estable dentro de la devolución. Se probó la misma secuencia de la captura —NC autorizada, efectivo confirmado y tres productos a reponer— y su repetición sin duplicar stock ni dinero. Si una devolución como DEV 26 quedó en ese estado, retomarla y pulsar **Finalizar devolución** tras actualizar el POS; no repetir la NC ni la entrega de efectivo.

La emisión conserva inicio de actividades. Para una NC anterior que no guardó ese campo, la vista usa la fecha de la factura asociada únicamente si coincide el CUIT. Se aceptan nombres completos de hasta 200 caracteres admitidos por los catálogos. El visor actual cubre NC A y B del emisor responsable inscripto de esta instalación.

Verificación de esta actualización: 336 pruebas web, 126 pruebas nativas y cinco pruebas HTTP aprobadas; lint y compilaciones correctos. Los casos nuevos fallaron antes de la corrección. Se conservaron las huellas de configuración fiscal, clientes, ventas, caja y stock existentes y no quedaron empresas temporales. No se volvió a emitir la NC ni se repitió el reintegro de DEV 26.

Si después de instalar la vista de NC sigue apareciendo un error al abrirla, cerrar la ventana completa del POS y volver a iniciarlo. Recargar la pantalla con Ctrl+R no reemplaza los componentes nativos que la aplicación ya tiene cargados. No realizar Cierre de caja para esta actualización: comprobantes y devoluciones guardados se conservan.
