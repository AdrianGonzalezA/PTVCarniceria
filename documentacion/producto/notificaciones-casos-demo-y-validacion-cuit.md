# Casos de prueba ocultos y validación de CUIT fiscal

11/12/2026. Usuario pidió retirar de la campanita los tres casos de su captura y continuará las pruebas con otro CUIT.

El listado y contador excluyen únicamente las ventas identificadas en FiscalInbox:HiddenSaleIds de appsettings.Notifications.Local.json. El archivo es local, está ignorado por Git y se recarga al cambiar. La exclusión no borra ni modifica ventas, cuenta corriente, pagos, impuestos, intentos fiscales ni historial administrativo. No filtra por CUIT ni por fecha: nuevos casos continúan visibles. Sin migraciones ni tabla general de notificaciones; ésta sigue en el backlog acordado.

Diagnóstico de la venta39.693,20: emisor y receptor30710106513; ARCA homologación informó último autorizado40 y FECompConsultar41 devolvió602 (no encontrado). La comprobación fue exclusivamente de lectura, sin solicitar CAE ni cambiar documentos fiscales. Regla10069 del manual oficial prohíbe receptor igual al emisor. Al construir una nueva solicitud se valida el CUIT emisor y RI POS muestra un mensaje específico, conservando la venta registrada.

Fuente oficial: [Manual WSFEv1 de ARCA, revisión4.8](https://www.arca.gob.ar/fe/ayuda/documentos/wsfev1-RG-4291.pdf), validación10069 y FECompConsultar.

La revisión encontró además que la conciliación actual conserva pendientes las coincidencias de encabezado porque el punto puede compartirse con otro emisor. Se evaluó recuperar CAE automáticamente, pero no se publica ese cambio: hace falta una serie explícitamente exclusiva o evidencia de pertenencia y comparar el desglose fiscal remoto/persistido; una respuesta incompleta tampoco prueba colisión. Se conserva el comportamiento existente y se agrega una prueba de no adjudicación sólo por encabezado. Este circuito ampliado queda en backlog después de la demo, separado de ocultar los casos indicados.
