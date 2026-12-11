# Notificaciones: comprobantes pendientes de ARCA

11/12/2026. Primera versión para la demo en main; luego se traslada a feature/ArquitecturaNubeSASS.

La campana de la cabecera muestra la cantidad de ventas fiscales pendientes de autorización de la empresa, sucursal, caja y cajero actuales. El listado se obtiene del servidor: no depende de localStorage ni se pierde al cerrar la pantalla o reiniciar. No requiere una tabla nueva ni migraciones; los estados de ventas y documentos fiscales son la fuente de verdad.

La consulta de pendientes se actualiza al registrar una venta y cada 30 segundos. Es sólo lectura: no contacta ARCA ni emite automáticamente. El cajero abre el buzón y elige «Validar y obtener comprobante». Se reutiliza el circuito existente de emisión/conciliación: consulta primero los intentos inciertos y conserva los bloqueos e idempotencia. Si ARCA no confirma, la tarea continúa pendiente. Los rechazos permanecen visibles y requieren revisar su causa; la campana no corrige datos fiscales.

Con CAE confirmado, el comprobante aparece en «Resueltos» y puede abrirse con el mismo visor y diseño de copia guardada. Resueltos incluye las ventas fiscales autorizadas del mismo alcance, con paginación. No se marca una tarea como realizada por cerrar el aviso. No se muestran identificadores internos como referencia comercial.

«Nueva venta» permite continuar aunque la solicitud fiscal siga en curso. La venta ya está confirmada; esa acción no la confirma nuevamente ni devuelve pagos. Las respuestas de una venta anterior no deben reemplazar datos ni imprimir el comprobante de una venta posterior. Si se cierra o recarga el aplicativo durante una consulta incierta, la siguiente validación conserva el mecanismo existente de conciliación.

Alcance inicial: facturas y tickets fiscales de las ventas propias de la caja/cajero. Notas de crédito pendientes, consolidación por responsables/otras cajas, avisos de pagos y un buzón general con tabla propia, asignaciones, leído/pospuesto/realizado, auditoría y tipos de tarea quedan como ampliación de backlog. El usuario aceptó esta primera versión sin tabla general para la demo.

Validaciones: pruebas unitarias de alcance, interfaz de campana/validación manual/visor/error y continuar vendiendo. No se reemitió la venta reportada ni se consultó ARCA por iniciativa del agente. La venta reportada conserva su estado pendiente hasta la validación operativa del usuario.
