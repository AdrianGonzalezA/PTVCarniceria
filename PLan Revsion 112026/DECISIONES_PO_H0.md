# POS Carnicerías — Decisiones del Product Owner posteriores a H0

**Estado:** 17/17 preguntas resueltas. **Carácter:** definiciones funcionales para ajustar el plan; **no constituye autorización para modificar código ni datos**.

## Criterios transversales

- Reutilizar lo implementado; no duplicar pantallas, servicios ni reglas.
- Preservar datos y comprobantes históricos. No recalcular importes fiscales históricos.
- Registrar auditoría de operaciones sensibles y garantizar integridad transaccional.
- Contrastar estas decisiones con `DIAGNOSTICO_IMPLEMENTACION_ACTUAL.md`, `MATRIZ_BRECHAS_VERIFICADA.md`, `PREGUNTAS_AL_PO.md` y `PLAN_EJECUCION_AJUSTADO.md` de H0.

## Respuestas del PO

### Q1 — Turno y caja física
- El turno identifica **caja física y cajero**.
- Al abrir, mostrar como referencia el saldo del último cierre de la caja física e identificar al cajero que lo realizó. El fondo inicial del nuevo turno es independiente y editable.
- **Punto a verificar antes de implementar:** la respuesta textual del PO fue «es caja física y cajero»; confirmar si la búsqueda del cierre anterior debe filtrar también por el mismo cajero o solo por caja física. No asumir una regla adicional sin confirmación.

### Q2 — Código interno
- Código interno = código principal existente del artículo; no crear otro campo.
- Mantener códigos alternativos y búsquedas por código principal, alternativos y demás criterios definidos en el relevamiento.

### Q3 — Separadores y presentación numérica
- Aceptar punto o coma como separador decimal en la entrada, desambiguando los separadores de miles.
- Mostrar formato es-AR: moneda con dos decimales y peso con tres, incluidos ceros finales.
- Seleccionar contenido de campos numéricos al recibir foco; conservar precisión interna de cálculos.

### Q4 — Costo opcional
- Permitir costo desconocido (`NULL`), sin sustituirlo por cero.
- No exigir costo en alta de artículo ni importación Excel; permitir venta sin costo conocido.
- Al informar un costo posterior, conservar su historial de vigencia.
- Adaptar validaciones y restricciones existentes mediante migración segura, sin pérdida histórica.

### Q5 — Consulta de CUIT/ARCA
- Buscar primero en clientes existentes; si no existe o faltan datos, consultar servicio autorizado de ARCA.
- Ante indisponibilidad de consulta, permitir carga manual, pero mantener validaciones fiscales obligatorias antes de emitir.
- Reutilizar flujo existente de clientes, condición fiscal y facturación.

### Q6 — Pagos parciales y rechazos
- Ejecutar cargos electrónicos solo tras confirmación final del proceso de pago.
- Si un instrumento fue aprobado y otro rechazado, conservar el aprobado y dejar venta pendiente para completar saldo sin cobrar dos veces.
- Ante resultado desconocido, consultar estado del proveedor antes de reintentar; auditar transacciones y conciliaciones.

### Q7 — Autorizaciones
- Administrador autoriza retiros extraordinarios de valores, ajustes de stock, diferencias de recepción y transferencias.
- Cajero opera ventas y caja habituales, pero no aprueba operaciones sensibles.
- Registrar solicitante, autorizador, fecha/hora y motivo.

### Q8 — Cierre de turno
- Mostrar reporte en pantalla y emitir impresión automática al confirmar si existe impresora configurada.
- Permitir descargar **PDF**, al cerrar y desde historial; también reimprimir.
- Incluir caja, cajero, apertura, ingresos por medio, retiros, diferencias, entrega y recepción de valores; espacios para firmas manuscritas.

### Q9 — Redondeo
- Mantener `AwayFromZero` en empates de medio centavo.
- Redondear cada renglón a dos decimales y luego sumar.
- No modificar comprobantes históricos; verificar coherencia venta/factura/IVA/ARCA mediante pruebas.

### Q10 — Reserva exclusiva de pieza trazable
- Reservar pieza al incorporarla a borrador; impedir uso simultáneo por otra venta o producción.
- Liberar al cancelar; pasar a vendida al confirmar.
- Recuperar reservas ante cierres inesperados y garantizar exclusividad transaccional y concurrencia.

### Q11 — Venta sin stock
- Parámetro «Permitir venta sin stock» = **Sí por defecto para artículos existentes, nuevos e importados**.
- Administrador puede establecer No por artículo.
- Permitir saldos negativos y regularizarlos con movimientos posteriores.
- Excepción invariable: pieza trazable única requiere disponibilidad y nunca admite stock negativo.

### Q12 — Libro IVA Ventas
- Ampliar datos fiscales persistidos para nuevos comprobantes; guardar snapshot fiscal inmutable de emisión.
- **Nunca recalcular históricos** por cambios posteriores en precios, impuestos o clientes.
- Identificar comprobantes históricos incompletos, mantenerlos visibles para revisión y contabilizarlos como pendientes, sin inventar datos.
- Exportar a Excel desde datos fiscales registrados; diferenciar registros completos/incompletos.

### Q13 — Remitos y transferencias
- Al confirmar despacho, descontar definitivamente stock del origen.
- **No usar estado ni depósito «en tránsito».** El remito documenta la salida.
- Al aprobar recepción, ingresar cantidades efectivamente recibidas en destino.
- Documentar diferencias sin bloquear recepción; administración revisa y resuelve.

### Q14 — Inventario y balance de masa
- Usuario autorizado registra conteo físico; **solo administrador aprueba ajustes**.
- Registrar cantidades, diferencias, ejecutor y aprobador.
- Balance de masa de cortes comerciales como control físico, sin stock teórico por corte anatómico.

### Q15 — Presentaciones de compra
- Equivalencia por artículo y presentación, común a proveedores y sucursales.
- Un artículo admite varios códigos de bulto (ej. caja x6 y x12); al recepcionar se convierten a unidades.
- No aplicar conversión de bultos en venta; aprovechar códigos alternativos existentes.

### Q16 — Estados de piezas trazables
- Estados: Disponible, Reservada, Vendida, Transferida, Consumida.
- Una pieza reservada no se puede utilizar en otra operación.
- Recuperación segura ante fallos; **solo administrador** puede liberar manualmente reservas bloqueadas, con auditoría.
- Conservar ID único, peso y origen.

### Q17 — Producción
- Módulo diferenciado dentro de la aplicación administrativa Angular, con rol Producción; sin otro instalador.
- Órdenes con múltiples insumos y múltiples salidas; sin correspondencia 1:1.
- Insumos no trazables pueden quedar negativos durante producción, aun si la venta sin stock está deshabilitada.
- Insumos trazables requieren disponibilidad real.
- Registrar masa de entrada, productos obtenidos y mermas clasificadas; diferencias no bloquean cierre.
- Orden cerrada inmutable; corrección mediante nueva operación.

## Riesgos y controles de aceptación

1. Integridad: pruebas de concurrencia en piezas trazables, idempotencia de pagos y no duplicación de recepciones.
2. Datos: respaldos, revisión de migraciones y aprobación expresa antes de cualquier cambio en BD.
3. Fiscal: snapshots de nuevas emisiones, coherencia de redondeo y reporte de incompletos históricos.
4. Seguridad: autorización por rol y auditoría completa de operaciones sensibles.
5. UX: entrada numérica es-AR, experiencia táctil, PDF de cierre y consulta de historial.

## Pendiente de aclaración puntual

**Q1:** confirmar alcance exacto del filtro del «último cierre» (caja física sola o combinación caja física+cajero). El resto de decisiones se consideran aprobadas.
