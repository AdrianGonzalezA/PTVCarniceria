# 02 · Armar una venta en el POS

**Revisión documental: 07/12/2026.** Contrastada con el código y los registros de desarrollo disponibles. La aceptación visual y el ensayo de demo los realiza el usuario; esta revisión no equivale a una prueba operativa nueva.

## Seleccionar lista de precios

Con turno abierto, elegí una **lista de precios** habilitada para la sucursal. El catálogo muestra todas las categorías activas y, dentro de cada una, los artículos con precio vigente y el stock disponible. Una categoría vacía sigue visible e indica que no tiene artículos con precio vigente en la lista seleccionada. El cliente y el tipo de comprobante se eligen después, al iniciar **Finalizar compra**.

La lista queda fija en cuanto el ticket tiene renglones; para usar otra, primero hay que cancelar ese ticket. El costo estadístico del artículo no determina el precio de venta: se aplica el valor de la lista elegida.

Con el turno abierto, la caja vuelve a consultar las existencias y las listas de la sucursal cada **5 segundos**, al recuperar la conexión y al volver a enfocar Electron. Un ajuste de stock hecho desde administración aparece sin reiniciar la caja. Si la consulta de stock o listas falla, se muestra un aviso y se detienen la carga de productos y el cobro hasta sincronizar; el ticket que ya estaba armado no se borra. Usá **Reintentar** o aguardá la próxima consulta automática.

Si administración deshabilita la lista seleccionada y el ticket está vacío, la caja elige la siguiente lista habilitada y avisa el cambio. Si el ticket ya tiene productos, conserva sus renglones y precios, pero no permite continuar ni recalcularlos con otra lista: hay que cancelar esa venta y elegir una lista vigente. La confirmación final y la reserva de stock siguen siendo validadas por el servidor.

## Categoría al abrir la caja

El catálogo inicia en **Vacuna** cuando está disponible. Para cambiarlo, seleccioná otra categoría y pulsá **☆ Usar al abrir** junto a su título. La elegida queda marcada **★ Predeterminada** y se recuerda en este perfil de caja de esta computadora, para la empresa/sucursal/caja actuales; no se copia a otras computadoras. Cambiar de categoría para atender una venta no cambia por sí solo la predeterminada. Si la preferida deja de estar disponible, se usa Vacuna o la primera categoría activa. Un problema al guardar la preferencia informa el error y permite seguir vendiendo.

## Buscar mientras escribís

**Producto / lector** muestra coincidencias parciales por nombre o código en toda la lista habilitada, sin limitarse a la categoría seleccionada. Desde **tres caracteres**, espera una pausa breve de **250 ms** y actualiza los resultados sin pulsar Enter. Escribir no agrega nada al ticket ni abre automáticamente un producto: elegí el resultado que querés vender. Podés seguir escribiendo durante la consulta; una respuesta antigua no reemplaza la búsqueda actual.

**Enter** mantiene la lectura exacta de códigos y etiquetas. Al borrar el buscador, vuelve la categoría activa; al elegir otra categoría se cancela la búsqueda. Los precios y las reservas de los renglones ya guardados no cambian por buscar o elegir una categoría.

## Agregar artículos

Podés elegir una categoría, buscar por nombre/código o escribir/leer un código en **Producto / lector**. El campo vuelve a quedar disponible para nuevas lecturas durante la operación. Al elegir un artículo se abre una ventana donde se ingresa:

- **Peso en kilogramos**, hasta tres decimales, si el artículo se vende por peso. Con balanza asignada, la caja lo lee automáticamente y lo actualiza mientras la ventana permanece abierta; no hay botón de lectura manual ni se pide PIN al comenzar. Si no hay lectura estable, reintenta; tras tres fallas consecutivas ofrece la excepción con PIN y motivo de un responsable habilitado. Sin balanza asignada, se ingresa manualmente.
- **Cantidad entera** si el artículo se vende por unidad. La modalidad y la unidad se definen en el catálogo, no al cobrar.

La venta común por peso no pide una cantidad adicional de piezas físicas. Una pieza trazable leída de su código registra internamente una pieza.

En el laboratorio, si la caja tiene asignada la balanza virtual, el botón **Leer QR** aparece junto a la búsqueda. Al pulsarlo, toma el ticket QR que muestra el simulador en ese instante y agrega todos sus cortes a la venta, cada uno con su propio peso y renglón. Esperá a que figure **Borrador guardado**. Si el simulador no está disponible, la venta en curso se conserva; abrilo y repetí la lectura. El simulador genera un QR nuevo cada 30 segundos con 3 a 6 artículos pesables distintos y sus PLU. Un QR ya agregado al ticket no se carga dos veces; tampoco puede quedar reservado en otro borrador de la misma sucursal ni volver a venderse después de confirmar. Si quitás un corte de un QR consolidado, se retira el grupo completo.

El POS compara la cantidad con el disponible y avisa **Stock insuficiente** antes de agregar. Si el stock cambia mientras se guarda, el servidor puede rechazar la modificación y el POS vuelve al último detalle efectivamente guardado. Esperá el estado **Borrador guardado**; ante un error usá **Reintentar**.

## Piezas trazables

Una etiqueta de pieza previamente recibida en la sucursal puede identificar el artículo y traer su peso. Al leerla, el POS presenta la pieza y los kilos de la etiqueta; ese peso queda fijo. Cada pieza ocupa **un renglón separado**, aun si dos piezas pertenecen al mismo artículo. El identificador y la cantidad física de una pieza aparecen también en el comprobante, separados del peso.

La lectura en venta **no crea stock**. La pieza debe haber ingresado antes por **Negocio → Recepción de piezas**. Un código no reconocido o una pieza ya usada se rechaza. La pieza mantiene reserva exclusiva y eventos de movimiento; el stock operativo se agrega por artículo y sucursal. La importación masiva desde ERP y la aceptación con dos cajas/periféricos reales siguen pendientes, como se describe en [06 · Límites](06-limites-y-problemas-frecuentes.md).

## Editar, descontar o cancelar

El detalle muestra una tabla con producto, cantidad o peso, precio e importe. Podés cambiar la cantidad de un renglón común o quitarlo con **×**. Un peso leído de balanza o de pieza trazable no se modifica: quitá el renglón si fue una lectura equivocada. Si tu permiso lo permite, podés aplicar un **descuento del ticket en pesos** e indicar un motivo. El descuento se refleja en el total; no es un descuento individual por artículo.

**Cancelar venta** libera la reserva de ese ticket y conserva su cancelación para auditoría. Un ticket borrador reserva stock disponible, pero **no descuenta existencia física**; el egreso ocurre al confirmar la venta. No confundas cancelar el ticket con anular una venta ya confirmada.

## Trabajar con tickets A–D

Las pestañas A–D están en la barra gris debajo del catálogo, a la izquierda de **Finalizar compra**. Permiten mantener hasta cuatro ventas en curso por caja, cajero y turno. Esperá a que termine **Guardando ticket…** antes de cambiar de pestaña. Cada pestaña marcada **Guardado** se recupera desde la base de datos al reiniciar Electron, junto con su reserva. Una edición que no llegó a guardarse antes de un corte de energía no se considera recuperada.

Confirmar o cancelar una venta afecta solo el ticket activo; los otros tickets continúan separados. Para cerrar la caja hay que resolverlos todos.

Cuando el detalle esté completo y guardado, pulsá **Finalizar compra**. El procedimiento continúa en [03 · Cobros y comprobantes](03-cobros-y-comprobantes.md).

Base técnica: [borradores y stock](../../SPEC-pos-sales.md) y [piezas trazables](../../SPEC-inventory-traceability.md).
