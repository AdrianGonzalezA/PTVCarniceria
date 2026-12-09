# Fechas argentinas y comprobantes desde el portal · 09/12/2026

## Motivo

Las capturas mostraron mm/dd/yyyy en Chrome y el rechazo de una copia PDF porque el portal exigía Electron. El usuario confirmó que Ver, Reimprimir y PDF deben funcionar desde el portal.

## Fechas

Se sustituyeron los selectores nativos por un campo dd/mm/aaaa con calendario propio en español. La implementación de DOM y formato está compartida en src/shared-ui; cada portal tiene un adaptador Angular/CVA para su instalación de Angular. Se conserva ISO yyyy-MM-dd en las señales válidas, formularios y API. Se admite entrada ddmmaaaa y se rechazan fechas imposibles, incluyendo años bisiestos.

Alcance: Comprobantes/reimpresión, devoluciones, historial, libro IVA, datos ARCA/inicio de actividades, recepción de mercadería, transferencias, recepción de transferencias, fechas de transferencias/cheques en cobros y reemplazos, y período del portal Central. También se localizó el inicio de actividades mostrado en Datos de empresa. Los límites diarios del historial y las horas impresas de cierre usan UTC−3.

La validación se aplica en las acciones de consulta/creación/confirmación y en formularios; no intercepta indiscriminadamente todos los botones. Cancelar, volver y quitar operaciones permanecen disponibles. La navegación por teclado conserva un día accesible al cambiar de mes y Escape cierra el calendario.

## Copias desde Chrome

El backend agrega GET /api/admin/receipts/sales/{id}/copy.html y /copy.pdf; los mismos sufijos existen para returns/{id}. Conservan organization.manage, aislamiento por empresa y no-store. Se usa StoredReceiptBuilder: sin autorización o datos suficientes devuelve el error existente, sin convertir un fiscal a ticket interno. No hay llamadas a WSFE ni a pasarelas para visualizar/descargar.

HTML y PDF comparten la representación generada desde snapshots, con logo dentro del emisor, cantidades de hasta tres decimales, precios/descuentos originales, datos fiscales, IVA por alícuota y contenido, CAE, QR, fecha y referencia original de la NC. Los tickets no fiscales conservan unitPrice/lineTotal y el descuento separado. Facturas A muestran netos; B conserva importes finales.

Chrome abre HTML en un diálogo con iframe sin permiso de scripts; el contenido aplica CSP y escape de texto. Reimprimir invoca el diálogo del navegador y no supone que el usuario haya confirmado la impresión. PDF descarga un archivo generado por PeachPDF, ya utilizado para cierres. QRCoder 1.9.0 genera el QR PNG en memoria; licencia incluida. Electron conserva el puente nativo.

## Fuentes técnicas

- [Formato mostrado por input date y valor ISO](https://developer.mozilla.org/en-US/docs/Web/HTML/Reference/Elements/input/date).
- [Restricciones de iframe y permiso de impresión](https://developer.mozilla.org/en-US/docs/Web/HTML/Reference/Elements/iframe).
- [Renderizadores PNG de QRCoder](https://github.com/Shane32/QRCoder/wiki/advanced-usage---qr-code-renderers).

## Verificación

Pruebas de control de fecha, bisiestos, entrada numérica, calendario/teclado, datos ISO enviados y cambio de sucursal con fecha inválida. Pruebas de visor/descarga sin puente y conservación del puente nativo; copia HTML/PDF protegida sin efectos financieros; cantidades fraccionarias, descuentos, facturas A/B y NC A/B. La validación visual de las ventanas queda a cargo del usuario.

Resultado técnico: 360 pruebas Web, 30 de Central, 8 de representación A/B/NC/cantidades y 6 HTTP de devoluciones/copias aprobadas. Lint y builds Web/Central correctos; bundle Web preparado también para Electron. Se conservan advertencias previas de presupuestos SCSS y CommonJS. El primer pase completo bajo carga tuvo tres timeouts en pruebas ajenas al cambio; el pase completo aislado aprobó sin cambiar límites ni omitir pruebas. API local actualizada (PID 18964), health healthy; la ruta de copia devuelve 401 sin sesión. No se manejaron ventanas ni se envió impresión física.
