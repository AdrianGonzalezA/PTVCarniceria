# Notas de crédito fiscales y no fiscales

11/12/2026. Ajuste para demo en main, trasladado luego a feature/ArquitecturaNubeSASS.

La devolución de una venta fiscal sigue necesitando su factura/ticket fiscal autorizado y genera la NC de la clase asociada mediante ARCA. No se cambia este control.

Una venta con ticket no fiscal permite devolución interna sin CAE. El bloqueo mostrado en la captura del usuario era un motivo de tres caracteres («dev»); el mínimo de cinco caracteres se mantiene y se explica junto al campo. No era una exigencia de ARCA para ese ticket.

Después de registrar el motivo y la distribución, confirmar los reintegros y finalizar la devolución, aparece «Ver nota de crédito no fiscal». Se conserva el diseño de ticket, logo de la empresa, artículos/cantidades/importes devueltos, motivo y número interno de devolución. No lleva letra/código fiscal, CAE ni QR de ARCA. Abrir, imprimir o descargar una copia no repite pagos, stock ni ajustes a cuenta.

La nota no fiscal se puede consultar desde Devoluciones recientes y desde Administración → Comprobantes y reimpresión. El backend sólo entrega notas de devoluciones no fiscales finalizadas, no canceladas, de la empresa/sucursal autorizadas y de su venta original. Para la primera versión se utiliza el visor web del comprobante también dentro de Electron; no requiere reemplazar el proceso nativo de las cajas abiertas.

Pruebas de interfaz reproducen la falta del botón; cubren apertura por GET sin llamadas de emisión/reintegro. Pruebas unitarias cubren elegibilidad y HTML seguro, formato de ticket y ausencia de autorización fiscal. No se ejecutan reintegros de la venta reportada por el agente; la aceptación del flujo con datos de demo corresponde al usuario.
