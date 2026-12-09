# Especificación funcional — POS, cobros, comprobantes y caja

## MEJ-00 — Apertura de turno
- Mostrar **solo** el saldo registrado al cierre del turno anterior como dato informativo, sin ventas ni desgloses anteriores.
- Permitir que cajero declare/edite el **fondo inicial real**, incluso si difiere del saldo previo o es cero.
- Persistir monto declarado, caja, turno, usuario, fecha/hora. No alterar identificación ni operatoria actual de cajas/turnos.
- Pruebas: saldo anterior 48.000, fondo declarado 18.000; saldo previo cero; apertura sin caja previa; validaciones existentes.

## BUG-01 / BUG-04 — Actualización de categorías y precios
- Administrador agrega categoría: aparece en POS abierto sin reinicio; diagnosticar caché, suscripción, sincronización y configuración de caja.
- Administrador modifica precio/lista: cajas abiertas ven precio vigente en **nuevas** selecciones/ventas, respetando lista aplicable; artículos ya agregados a venta en curso no cambian inesperadamente.
- Probar con dos cajas abiertas y listas diferentes. No presuponer solución técnica.

## BUG-02 — Búsqueda transversal de artículos
- En **todo** lugar donde se busque artículo: descripción, código interno, código de barras principal, todos los alternativos.
- Conservar ABM actual de códigos; no crear un nuevo sistema de códigos.
- Casos: POS, precios, compras, stock, transferencias, ajustes, inventario y producción si aplica; escáner y búsqueda textual.
- Evitar resultados duplicados del mismo artículo y errores ante coincidencias ambiguas.

## BUG-03 / MEJ-07 — Consistencia y ergonomía
- Moneda: separador de miles y 2 decimales; peso kg: separador de miles y 3 decimales con ceros finales; configuración AR (p. ej. $ 12.345,67 / 1,350 kg).
- Revisar pantallas, reportes, comprobantes, exportaciones, campos editables y cálculo interno; no confundir representación con precisión persistida.
- Al abrir ventana o paso de wizard, foco en el control que requiere acción; en campos numéricos, seleccionar valor existente al enfocar; Enter/Tab con orden lógico; sin acciones involuntarias.

## MEJ-01 — Precio de costo en alta
- Ocultar campo en alta de artículo, **no borrar del modelo ni migrar eliminando columna**.
- No bloquear alta si no se ingresa costo; respetar restricciones existentes de manera compatible (valor permitido/valor por defecto según esquema real).
- Revisar edición e importación solo por impacto de validaciones; no inventar una gestión de costos nueva.

## MEJ-02 — Cliente y comprobante en cobro
1. Retirar selección de cliente de la pantalla principal de venta.
2. En cobro, combo `Consumidor Final` (predeterminado) / `Otro`.
3. Al elegir `Otro`, solicitar CUIT y mostrar siempre `##-########-#`; validar dígito verificador; almacenamiento/API pueden usar solo dígitos.
4. Buscar CUIT primero en BD local; verificar **completitud mínima** de los datos fiscales que el servicio ARCA utilizado efectivamente provee.
5. Si cliente no existe o faltan datos, consultar ARCA y completar los campos disponibles; no inventar datos ante fallo. Registrar procedencia/fecha de consulta según arquitectura existente.
6. Determinar comprobantes habilitados según condición fiscal del emisor y receptor y reglas vigentes; presentar solo opciones válidas. No fijar reglas fiscales desde suposiciones.
7. Evitar llamadas ARCA redundantes cuando registro local esté completo. Revisar manejo de fallas y privacidad de datos.
- **Fuera de alcance separado:** rediseñar por ahora la recuperación de venta cobrada pero no autorizada fiscalmente; se desestimó como requerimiento independiente para evitar solaparse con MEJ-02.

## BUG-05 — Redondeo por ítem y totales
- Calcular renglones con precisión adecuada; redondear **importes monetarios por ítem a 2 decimales** según regla consistente; luego sumar importes redondeados para netos, IVA por alícuota y total, evitando redondeos adicionales incompatibles.
- Definir explícitamente en diagnóstico la regla técnica de desempate (p. ej. mitad hacia arriba) y cotejar con comportamiento fiscal vigente antes de cambiar código; el PO aprobó **criterio por ítem y posterior sumatoria**, con pruebas y ajustes posteriores.
- Probar 10,5% y 21%, cantidades fraccionarias, comprobantes A/B/C según habilitación, precios IVA incluido, históricos y diferencias de centavos.
- Valores enviados a ARCA, registrados y mostrados deben conciliar. No recalcular históricos con alícuotas actuales.

## MEJ-03 — Wizard gráfico de cobro
### Flujo
1. Mostrar total de venta y medios como opciones grandes/táctiles.
2. Elegir medio; mostrar subflujo específico y **datos del instrumento**.
3. Añadir pago **preparado** a grilla con importe y detalle; permitir editar/quitar antes de confirmar.
4. Repetir para pago mixto; reutilizar saldo pendiente que **ya está implementado**.
5. Al confirmar la operación completa, iniciar ejecución efectiva de pagos integrados y registrar imputaciones. No ejecutar cargos al agregar a grilla.
6. Ante rechazo: mantener wizard, venta y datos; permitir sustituir medio rechazado; **no repetir aprobados**. Ante resultado incierto, consultar estado antes de reintentar.
7. Finalizar venta solo cuando se satisfagan condiciones de cobro y consistencia; registrar referencias y auditoría.

### Datos por medio (según aplicabilidad)
- Efectivo: importe recibido, vuelto.
- Tarjeta manual: marca (Visa, Mastercard, Naranja, etc.), procesador/terminal (Clover, POSnet, etc.), lote, cupón, autorización y demás datos que correspondan.
- Cheque: banco, sucursal, número, titular, CUIT con formato, fecha de emisión, fecha de cobro e importe.
- Cuenta corriente: cliente, cuenta, importe imputado y referencia; **es un medio combinable** y debe reutilizar lógica existente.
- Transferencia: entidad, importe, fecha, referencia y datos disponibles.
- Mercado Pago/Clover integrados: ID de transacción, estado, terminal, respuesta del proveedor y referencia de conciliación.
- Guardar **una fila por instrumento/medio**; nunca solo el total agregado por tipo.

### Seguridad y consistencia
- Estados mínimos: `preparado`, `en proceso`, `aprobado`, `rechazado`, `resultado incierto` (nombres técnicos a adaptar).
- Idempotencia por intento y conciliación por referencia de proveedor; no suponer transacción atómica entre proveedores.
- Planificar recuperación cuando un medio aprueba y otro rechaza; no cobrar dos veces ni eliminar evidencia. Confirmar con PO si un proveedor requiere un orden de captura o políticas de reversión específicas.
- Simuladores/homologación antes de hardware real. No cambiar integraciones existentes sin pruebas.

## MEJ-04 / MEJ-05 / MEJ-06 — Caja
- Retiros durante turno: efectivo, cheques, cupones y otros valores; registrar instrumento, cantidad/importe, quien retira, quien entrega/recibe, fecha/hora, caja/turno y auditoría.
- Vista turno en curso desde POS: fondo inicial, cobros por medio, retiros y saldo; informativa, **sin cerrar ni modificar movimientos**; no imprimir vista previa según decisión revisada.
- Cierre: caja, turno, cajero, horarios, fondo inicial, ingresos por instrumento, retiros, entregas y saldo final; detalle de cheques/cupones; importes alineados a derecha.
- Imprimir cierre (impresora configurada; comprobar formatos soportados), consultar y reimprimir cierre archivado.
- Consulta histórica en Administrar → Negocio: filtros caja, cajero y período, detalle y reimpresión. **Primero revisar lo ya desarrollado**.
- No modificar el modelo de cajas ni la operatoria actual de turnos.

## MEJ-08 — Consulta operativa de comprobantes
- **Agregar filtro por tipo** en consulta existente; combinar con filtros actuales; no crear consulta duplicada.

## FUN-01 — Libro IVA Ventas independiente
- Consulta separada de comprobantes operativos, en Administrar → Negocio, **solo administrador**.
- Por comprobante: fecha, tipo, punto de venta, número, CUIT, razón social, condición fiscal, netos gravados por alícuota, IVA por alícuota, exentos, no gravados, otros tributos, total.
- Filtro período; totales por columna; exportación Excel. Basarse en **datos fiscales históricos registrados**, no recomputar con configuración vigente.
- Verificar que la estructura satisfaga las necesidades del Libro IVA y regulación aplicable; no asumir que la exportación ya equivale a un archivo oficial de presentación.
