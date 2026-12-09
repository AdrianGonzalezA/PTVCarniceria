# 06 · Límites actuales y problemas frecuentes

**Revisión documental: 07/12/2026.** Contrastada con el código y los registros de desarrollo disponibles. La aceptación visual y el ensayo de demo los realiza el usuario; esta revisión no equivale a una prueba operativa nueva.

## Qué significa cada mensaje

| En pantalla | Qué hacer |
| --- | --- |
| **Caja no disponible** | Pedir a un administrador que revise el estado de la caja y la credencial del perfil Electron. |
| **Abrí el turno para comenzar a vender** | Identificarse como el cajero responsable y abrir caja con el fondo inicial real. |
| **Stock insuficiente** | Reducir cantidad, elegir otro artículo o pedir que se registre una entrada/ajuste autorizado. No forzar la venta. |
| **Guardando ticket…** | Esperar antes de cambiar de A–D o cobrar. Si aparece error, usar **Reintentar** y verificar el detalle persistido. |
| **Orden Mercado Pago pendiente** | Esperar la consulta automática o usar **Consultar pago**. En un cobro de cuenta, si falla la cancelación, **Dejar pendiente y seguir** conserva la orden para retomarla; se puede atender a otro cliente, pero no cobrar otra vez al mismo cliente hasta aclarar el estado. |
| **Balanza sin lectura estable** | Esperar los reintentos automáticos, revisar el simulador o equipo y, si corresponde, pedir una excepción autorizada con PIN y motivo. |
| **Cierre bloqueado** | Revisar los cuatro tickets A–D, cobros y retiros pendientes del turno; cerrar sesión no equivale a cerrar caja. |
| **ARCA pendiente o error** | La venta puede estar ya registrada. Usar **Consultar ARCA / reintentar**; no repetir ticket y pago. |
| **No se pudo imprimir/guardar PDF** | Confirmar en **Venta confirmada** que la operación existe; reintentar solo la salida del comprobante. |

## Alcance que todavía no debe prometerse

- **Fiscalidad:** ARCA funciona en homologación. El ticket/factura fiscal producido allí es de prueba y carece de validez fiscal productiva. Las alícuotas reales y datos del emisor/receptor deben validarse antes de un despliegue.
- **Mercado Pago:** el POS consulta automáticamente órdenes pendientes mientras la ventana de cobro está abierta. Falta un webhook HTTPS público y conciliación de fondo cuando la ventana está cerrada. No hay flujo de reintegro integrado.
- **Otros medios:** débito, crédito, transferencia y cheque se anotan como medios declarados; no se liquidan automáticamente con adquirentes o bancos. No hay cartera de cheques, depósito, rechazo ni ECHEQ.
- **Inventario trazable:** hay recepción individual y por documentos, reserva exclusiva en venta/producción, consumo y eventos por pieza. El saldo se agrega por artículo/sucursal. La integración masiva con ERP y la aceptación operativa con dos cajas y recuperación tras corte real siguen pendientes.
- **Hardware:** Administración permite crear dispositivos y asignarlos por caja, con controlador, COM y velocidad; ESC/POS incluye ancho de papel. La balanza virtual usa un canal local, genera peso y QR, y no acredita compatibilidad con una balanza física. El protocolo, la impresión y el pesaje del equipo del cliente deben ensayarse. En Caja B está pendiente verificar la lectura del simulador: el último intento documentado devolvió `VIRTUAL_DEVICE_UNAVAILABLE`.
- **Caja:** el cierre del POS solicita efectivo contado y entregado, calcula la diferencia contra el saldo registrado y conserva el informe; el saldo contable no sustituye contar el cajón. No se documenta una resolución administrativa de diferencias como función terminada. El cierre se bloquea por borradores, cobros o retiros pendientes.
- **Histórico:** la base local contiene datos ficticios de desarrollo y no constituye un histórico comercial real.

## Para transformar esta base en manual definitivo

1. Recorrer cada procedimiento con cajeros y administradores en la versión que se vaya a distribuir.
2. Incorporar capturas actuales del **POS tomadas dentro de Electron** y capturas de administración, indicando versión y resolución de pantalla.
3. Validar con la empresa las reglas de turno, permisos, descuentos, cuenta corriente, devoluciones y cheques.
4. Validar con la contadora los comprobantes, impuestos, datos obligatorios y salida ARCA antes de sustituir ejemplos de homologación.
5. Documentar instalación, impresoras/balanzas reales, contingencia sin red y soporte una vez definidos los dispositivos y el despliegue.

Para estado técnico y trabajo pendiente, consultar [README del proyecto](../../README.md) y los archivos `tasks/` del repositorio.
