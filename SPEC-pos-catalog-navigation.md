# Navegación de catálogo del POS

Solicitud y aclaración del usuario: 07/12/2026.

## Categoría inicial

Al cargar el catálogo, seleccionar la preferencia válida de esta empresa/sucursal/caja en el perfil local de Electron. Sin preferencia, usar Vacuna (o el alias Vacuno); si no existe, la primera categoría activa. Un botón Usar al abrir en el encabezado permite guardar explícitamente la categoría seleccionada, sin alterar tickets ni llamar a la base. Se identifica la predeterminada. Cambiar de categoría normalmente no cambia la preferencia. Una preferencia ausente/inactiva o un error de almacenamiento no bloquea vender. El alcance es local, no una configuración sincronizada entre computadoras.

## Búsqueda por escritura

El campo Producto / lector consulta coincidencias parciales de texto en toda la lista habilitada, desde tres caracteres, con 250 ms de pausa para agrupar pulsaciones. No exige Enter. Se conserva el umbral mínimo del endpoint existente. Escribir no agrega artículos ni abre el editor de un resultado único. Enter mantiene la búsqueda exacta de código y la lectura de EAN/QR/piezas.

La búsqueda sigue editable mientras consulta. Respuestas anteriores no sustituyen una consulta nueva, la categoría seleccionada, otro ticket o lista. Borrar el texto restaura la categoría activa; elegir una categoría cancela la búsqueda. Destruir la pantalla cancela el temporizador. Los errores de red permiten corregir el texto o reintentar. No se modifican reservas, precios de renglones ni cobro.

## Verificación

Pruebas de inicio en Vacuna, persistencia al reabrir, preferencia retirada, búsqueda sin Enter, última consulta vigente, borrar búsqueda y lectura exacta con Enter. Regresión Web, lint y build; validación visual a cargo del usuario. Sin migraciones ni nuevas bases.

## Resultado del 07/12/2026

Implementado en el POS: preferencia local con Vacuna por defecto, botón explícito, búsqueda global parcial con 250 ms desde tres caracteres, campo editable durante la consulta y controles de respuesta vigente para texto, códigos y piezas. Ocho casos nuevos se sumaron a la suite del POS: 90/90 focalizados y 316/316 Web completos aprobados. Lint, build Web y preparación de bundle correctos. No se modificó la base, no se ejecutaron ventas ni se inspeccionaron ventanas; la revisión visual corresponde al usuario. Para ver esta versión se requiere reabrir la caja.
