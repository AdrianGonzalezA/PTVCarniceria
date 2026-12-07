# 03 · Cobrar y entregar un comprobante

## Cerrar el ticket

Con el borrador guardado, pulsá **Finalizar compra**. El cierre avanza en tres pasos: **1. Cliente**, **2. Comprobante** y **3. Cobro**. Podés volver a un paso anterior antes de comprometer una operación de pago. Al reabrir una venta con pagos ya iniciados, el POS recupera directamente el cobro pendiente.

En **Cliente**, elegí **Consumidor final** u **Otro**. Para **Otro**, ingresá un CUIT válido. Al continuar, el POS consulta la ficha fiscal local y ARCA homologación; si ARCA no responde o el certificado carece de autorización, podés seleccionar la condición fiscal manualmente y completar los datos requeridos. En **Comprobante**, elegí entre las opciones disponibles para la condición fiscal del cliente. En **Cobro**, revisá el resumen de cliente y comprobante y asigná uno o varios medios: **efectivo, débito, crédito, transferencia, Mercado Pago, cheque y cuenta corriente**. Podés registrar varias operaciones del mismo medio; cada una conserva su propio importe y datos. Solo el efectivo admite un importe mayor al saldo y genera vuelto; los demás importes no pueden superar lo adeudado. Antes de registrar pagos, podés volver al paso anterior sin perder lo ingresado.

La consulta de un CUIT sin ficha fiscal local completa utiliza el padrón real de **ARCA homologación**. Si el servicio no devuelve una ficha completa o falla la comunicación, el POS no inventa datos: permite completar y verificar la ficha manualmente. La condición fiscal y los datos del receptor se deben revisar antes de emitir un comprobante.

El **efectivo** solo pide importe recibido. **Débito y crédito** piden marca, procesador o terminal, lote, cupón y autorización. **Transferencia** pide entidad de origen, fecha y referencia. **Cheque** pide banco, sucursal, número, titular, CUIT del titular, fecha de emisión y fecha de cobro. Débito, crédito, transferencia y cheque son hoy **registros manuales del medio declarado**; el POS no verifica esas operaciones con bancos o adquirentes. Mercado Pago sí exige una orden acreditada y verificada por la API. El cheque todavía no tiene cartera, depósito ni rechazo gestionados en la aplicación.

En **marca de tarjeta**, **procesador**, **entidad de transferencia** y **banco del cheque**, el campo ofrece sugerencias del catálogo de configuración. Podés elegir una sin escribir o ingresar un nombre distinto si falta. Las marcas se filtran según débito o crédito; las transferencias ofrecen bancos y billeteras, y el cheque solo bancos. Los demás campos corresponden a datos de esa operación y se completan manualmente. Si falla la consulta del catálogo, el cobro sigue disponible con ingreso manual.

## Mercado Pago: QR dinámico, QR fijo o Point

1. Marcá **Mercado Pago** y verificá el importe asignado a ese medio.
2. Elegí **QR dinámico**, **QR fijo del puesto** o **Terminal Point** y pulsá **Solicitar cobro**. El dinámico genera un QR para esta venta; el fijo reutiliza el QR de la caja, pero crea una orden por el importe de esta venta; Point envía la orden a la terminal vinculada.
3. Esperá a que la orden figure **Acreditado**. Mientras el cierre permanezca abierto, el POS consulta automáticamente cada 5 segundos. **Consultar pago** permite verificar manualmente si hace falta.
4. Solo entonces pulsá **Registrar pagos y confirmar venta**. La acreditación externa por sí sola **no cierra** el ticket ni descuenta stock.

Si la orden sigue **Pendiente**, no vuelvas a cobrar por otro medio ni generes otra orden para el mismo ticket sin aclarar su estado. **Cancelar orden** se usa únicamente para una orden no acreditada; un resultado incierto requiere nueva consulta. Si se cierra la ventana de cobro, la consulta automática se detiene; al volver a abrir el ticket se recupera la orden y se consulta nuevamente.

Mercado Pago aparece solo si la caja y el turno actuales tienen QR o Point configurado; el selector muestra únicamente esos modos. El QR fijo requiere que el `external_id` de la caja corresponda a un puesto QR activo e integrado de Mercado Pago; no es el ID numérico del puesto. Si falla la consulta de pasarelas, podés seguir con medios manuales, pero no iniciar un cobro integrado nuevo. Una orden previa permanece visible para consultar o cancelar aunque la configuración de la caja haya cambiado; no se puede quitar mientras esté activa o incierta. Clover sandbox puede probarse desde Administración, pero aún no se ofrece para cobrar en el POS sin terminal y confirmación del pago.

## Cuenta corriente y saldo a favor

Cuando el cajero tiene permiso y el cliente está activo con **cuenta corriente habilitada**, puede seleccionar **Cuenta corriente** como medio de pago y buscarlo en la ventana de cobro. Allí indica el importe a imputar y una referencia opcional; puede dejar **todo o parte** del ticket a cuenta y/o aplicar parcial o totalmente un saldo a favor existente. El importe cargado a cuenta **no entra a caja**; el saldo a favor aplicado **no ingresa por segunda vez**. El resto debe cubrirse con los medios de pago elegidos.

Para cobrar deuda fuera de una venta, abrí el menú superior de la caja y pulsá **Cobrar cuenta corriente**. Elegí cliente, importe y uno o varios medios con sus importes. Se usan los mismos medios de la venta; solo el efectivo puede generar vuelto. La propuesta aplica primero a ventas más antiguas, pero podés activar **Asignar importes a ventas manualmente**. Un excedente del importe cobrado frente a la deuda queda como saldo a favor. Al confirmar se emite un **recibo interno no fiscal** con el desglose de medios; no es una factura. Si el resultado de red es incierto, usá **Reintentar cobro** sobre la misma operación, no cargues un cobro nuevo.

Para usar **Mercado Pago** en una cobranza, asignale un importe, elegí uno de los modos habilitados para esa caja y pulsá **Solicitar cobro**. Esperá **Acreditado** antes de confirmar el recibo; **Consultar pago** verifica el estado y la ventana lo consulta automáticamente cada 5 segundos. Si se cierra Electron, al volver a **Cobrar cuenta** se recupera la operación pendiente. Una orden pendiente o con cancelación incierta no se puede reemplazar por otro medio dentro de esa operación. Si Mercado Pago no confirma la cancelación, pulsá **Dejar pendiente y seguir**: la caja conserva la orden en **Mercado Pago · por conciliar**, sin generar recibo, y permite atender a otro cliente. **Retomar** vuelve a consultar la orden. No cobres de nuevo a ese mismo cliente hasta aclarar el pago; la caja bloquea otra cobranza de cuenta a su nombre en ese perfil. Esta lista depende del perfil local de Electron y del turno; la conciliación entre turnos/equipos está pendiente. Débito, crédito, transferencia y cheque siguen siendo registros manuales; el POS no consulta a sus proveedores.

## Buscar y completar el comprador

En **Cliente**, elegí únicamente **Consumidor final** u **Otro** y continuá. Todos los datos se piden en **Comprobantes**.

Si elegiste **Otro**, al entrar o volver a **Comprobantes** aparece primero **CUIT / CUIL del cliente**, con el cursor listo para escribir. Después se muestran el tipo de comprobante, la búsqueda y los demás datos.

En **Comprobantes**, podés buscar por nombre, apellido, CUIT/CUIL/DNI, código, email o teléfono. Desde tres caracteres se muestran coincidencias; seleccioná la ficha y revisá sus datos. **Actualizar desde ARCA** vuelve a consultar el padrón aunque ya tengamos una ficha. La respuesta válida actualiza sus datos fiscales; si falla o llega incompleta, se conservan los datos anteriores y se permite completar manualmente. Email y teléfono se cargan manualmente.

En **Comprobantes**, podés corregir contacto, documento y domicilio. **Guardar ficha del cliente** conserva los cambios; al continuar también se guardan las fichas nuevas o corregidas que estén completas. Si otra sesión cambió la ficha se informa y debés volver a buscarla antes de guardar.

Para consumidor final que solicita copia por email, marcá esa opción e ingresá un correo válido; nombre y teléfono son opcionales y el documento depende de la operación. **El email queda guardado con la compra; el envío por correo todavía no está habilitado.** [Detalle y fuentes](../producto/clientes-datos-arca-y-contacto.md).

## Tipo de comprobante y datos del receptor

El comprobante se selecciona en el segundo paso del cierre. Si elegiste **Otro** como cliente, allí se muestra la condición fiscal detectada o podés elegir **Consumidor final**, **Responsable inscripto**, **Monotributista** o **Exento** manualmente. Para comprobantes fiscales, también podés buscar una ficha fiscal guardada y completar nombre/razón social, DNI o CUIT, domicilio, localidad y provincia. Podés corregir esos datos para la venta y añadir un número de pedido u orden de compra. El cierre valida los campos requeridos y guarda una copia de los datos fiscales en la venta para que futuros cambios del cliente no alteren el comprobante emitido.

Con el emisor responsable inscripto que admite esta versión, **Consumidor final** puede recibir **factura electrónica B** o **ticket fiscal B** de la integración actual. Para **Responsable inscripto** o **Monotributista** se ofrece **factura electrónica A**; para **Exento**, **factura electrónica B**. El ticket fiscal de la Hasar de laboratorio solo admite consumidor final y desaparece para los demás. Si cambia la condición fiscal mientras está seleccionado ese ticket, el cierre pasa a factura electrónica. El **ticket no fiscal** permanece como comprobante interno y **no reemplaza una factura ni otro comprobante fiscal válido**. Fuentes: [clases de comprobantes según emisor y receptor](https://arca.gob.ar/facturacion/regimen-general/) y [comprobantes no válidos](https://www.arca.gob.ar/facturacion/comprobantes/tipos.asp).

Al pulsar **Confirmar venta**, primero se registra la venta con pagos y egreso de stock. Si se pidió un comprobante fiscal, después se consulta **ARCA homologación**. Solo cuando la pantalla informa CAE autorizado se habilita la salida fiscal de prueba. Si ARCA falla, **la venta ya quedó registrada**: usá **Consultar ARCA / reintentar**; no repitas la venta ni el cobro.

La instalación actual es de prueba: los comprobantes fiscales se identifican como **sin validez fiscal**. No entregar esas salidas como facturas productivas.

En una **factura B**, el precio de cada artículo es final e incluye IVA. La columna **Impuesto** indica su alícuota o tratamiento fiscal; el resumen muestra neto, IVA incluido y total por alícuota. Es un desglose informativo: el IVA no se agrega nuevamente al importe a pagar. En una **factura A**, los importes de los artículos son netos y el IVA aparece discriminado en el resumen. Los importes proceden de la venta confirmada, de modo que cambios posteriores en los impuestos del catálogo no alteran el comprobante. El mismo criterio se muestra en el PDF y en la salida térmica de factura electrónica.

## Ver, imprimir o guardar

Al cerrar una venta, el comprobante se envía automáticamente **solo si la caja tiene una impresora asignada**. La comandera ESC/POS de 58 u 80 mm puede imprimir ticket no fiscal, ticket fiscal de homologación o factura electrónica con CAE y QR después de la autorización de ARCA. La impresora de texto serial entrega un ticket textual. La Hasar SMH/P-441F de laboratorio imprime ticket no fiscal y, tras el CAE, ticket fiscal B para consumidor final; no recibe facturas electrónicas. En **Venta confirmada**, **Ver comprobante** abre una ventana del POS con el ticket o la factura de esa compra, sin descargar archivos ni repetir la venta o la emisión. Cerrá esa ventana para volver a la caja. Si no se puede abrir, la venta permanece confirmada y podés reintentar. El envío por correo todavía no está implementado. Pulsá **Descargar comprobante** para guardar el PDF en Descargas; los comprobantes fiscales requieren autorización previa. La pantalla confirma la descarga sin mostrar la ruta. Una falla de impresión o descarga **no repite ni deshace** la venta; ante un resultado incierto, revisá el papel y el estado del equipo antes de cualquier nueva acción.

Base técnica: [cobro y turno](../../SPEC-pos-checkout.md), [Mercado Pago](../../SPEC-mercado-pago.md), [cuenta corriente](../../SPEC-customers-credit.md) y [dispositivos](../../SPEC-device-emulation.md).

## Accesos del menú de caja

La cabecera mantiene como botones amarillos **Cierre de caja** (o Abrir caja cuando corresponde) y **Retirar dinero**. El menú superior reúne **Cobrar cuenta corriente**, **Stock** cuando el usuario tiene permiso y **Cerrar sesión**, además de los accesos administrativos que correspondan. **Devoluciones / Notas de crédito** abre el circuito de devolución para usuarios con permiso específico; ver [guía de devoluciones](../producto/devoluciones-y-notas-de-credito.md). Seleccionar una operación disponible cierra el menú y abre su pantalla habitual.
