# Búsquedas con sugerencias y fechas argentinas

Pedido del 09/12/2026. El usuario confirmó conservar grillas para listados e informes; las coincidencias de búsqueda deben sugerirse bajo el mismo textbox. Aclaración posterior del 09/12: en reimpresión se busca también por nombre o CUIT del cliente, además de número de comprobante e identificación de venta/devolución.

## Interacción común

Textbox con rol combobox, sugerencias listbox de selección única, etiqueta accesible, estado de carga y sin coincidencias. Escritura consulta con demora breve; flechas recorren opciones, Enter selecciona, Escape cierra y Tab conserva navegación normal. Selección abre detalle/editor o elige la entidad; nunca guarda cambios ni registra ventas por sí sola. El lector y los códigos de balanza conservan su tratamiento especial en caja.

Los listados sin búsqueda y los informes permanecen en grilla. Los selectores de clientes ya necesarios para facturación/cuenta corriente no se eliminan. Las sugerencias respetan permisos y empresa/sucursal.

## Fechas

Presentación es-AR: dd/MM/yyyy, hora 24 horas y zona Argentina UTC-3. Fechas fiscales puras conservan su día calendario. Mantener ISO y UTC en contratos y almacenamiento; no transformarlos en texto localizado para persistir. Visor, PDF/tickets y administración central deben seguir la misma convención. Los campos usan texto dd/mm/aaaa y calendario propio en español, compartido entre el portal y Central, sin depender del idioma de Chrome/Windows. Se conservan valores ISO en formularios/API; se valida antes de consultar o confirmar sin bloquear cancelar/volver. Se acepta también ddmmaaaa al escribir.

## Alcance revisado

Inventariados 23 inputs de búsqueda en administración, POS, devoluciones, cobranzas y producción. Reutilizar un autocompletado común y verificar cada adaptación sin sustituir reportes por resultados de búsqueda. Las validaciones en ventanas siguen a cargo del usuario.
