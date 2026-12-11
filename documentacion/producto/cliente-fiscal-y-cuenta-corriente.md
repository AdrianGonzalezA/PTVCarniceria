# Cliente del comprobante y titular de cuenta corriente

11/12/2026. Decisión del usuario para la demo en main: se puede facturar a Juan e imputar el saldo a cuenta de Pedro. El mismo ajuste se traslada a feature/ArquitecturaNubeSASS.

El receptor fiscal y el titular de la cuenta son roles independientes. En Comprobantes se elige a quién se emite la factura y se conservan sus datos fiscales. En Pagos se elige la cuenta que recibe el cargo o cuyo saldo a favor se utiliza. La selección de una cuenta no cambia el destinatario de la factura.

Se retiró la igualdad obligatoria de IDs en la interfaz, la preparación de checkout y la confirmación de venta. Permanecen permisos de cuenta corriente, empresa de ambos clientes, actividad/habilitación de crédito, montos y saldo disponible, confirmación del cargo, validación fiscal y comparación de los datos del comprobante con la ficha fiscal seleccionada. Un ticket no fiscal sigue sin aceptar una referencia fiscal incompatible.

La deuda y una devolución a cuenta se imputan al titular de la cuenta elegida. El comprobante fiscal conserva su propio receptor. La operación no representa un ingreso de efectivo por la porción cargada a cuenta.

Prueba web reproduce el bloqueo original con IDs distintos y luego comprueba botón habilitado y envío de ambos IDs/nombre/importes separados. Prueba C# conserva receptor y deudor distintos en el modelo y cargo, sin efectuar una venta. Revisión estática de ambos endpoints, guardado, devoluciones y emisión fiscal. No se ejecutó confirmación de ventas ni emisión fiscal en datos de demo para validar. La aceptación operativa corresponde al usuario.

El cambio se aplica primero a main/API local5197 y bundle Electron. Las cajas abiertas requieren Ctrl+R; el ticket persistido se conserva, pero puede requerirse volver a elegir datos del cobro/comprobante. El traslado a feature es de código: el SaaS queda detenido y su instalador/imagen deben recompilarse al retomar después de la demo.

En Venta confirmada se muestra «Receptor del comprobante» con el nombre fiscal y «Titular de cuenta corriente» con nombre/código del deudor, una sola vez aunque se use cargo y saldo a favor. Antes sólo se veía el deudor bajo «Cliente», lo que podía interpretarse como receptor fiscal. Verificación de sólo lectura de la venta señalada y su documento preparado: mismo CUIT fiscal, diferente registro de cuenta; el usuario confirmó que era el CUIT elegido. No se consultó ni reintentó ARCA, y se conservó el estado pendiente de conciliación. Prueba web de Juan/Pedro reproduce y cubre la distinción visual.
