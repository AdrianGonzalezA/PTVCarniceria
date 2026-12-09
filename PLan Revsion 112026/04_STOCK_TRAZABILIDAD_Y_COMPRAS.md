# Gestión de Stock — Especificación funcional

**Ubicación confirmada:** `Administrar → Negocio → Gestión de Stock`. **Excepción:** configuración de artículos en `Administrar → Configuración → Artículos`.

## Modelo de artículos y existencias
- Corte comercial vendido por kg sin stock teórico propio; agrupador anatómico (p. ej. lomo) agrupa presentaciones comerciales; inventario físico/balance de masa, sin asignar cada corte a una media res concreta.
- Artículo con stock cuantitativo (p. ej. vino, carbón).
- Pieza individual trazable (p. ej. nalga envasada al vacío): identificador único **distinto del peso**, peso real, código/etiqueta, origen y estado; salida por venta o consumo en producción.
- Media/cuarto de res como masa de origen, varias piezas abiertas y proveedores/frigoríficos simultáneos; no imponer genealogía pieza-corte 1:1.
- Trazables de origen proveedor o producción interna; conservar historia aun cuando ya no estén disponibles.

## MEJ-09 — Venta sin stock por artículo
- Campo `Permitir venta sin stock` configurable por artículo en `Administrar → Configuración → Artículos`.
- En artículos con control cuantitativo: habilitado permite negativo; deshabilitado impide egreso que exceda disponibilidad.
- Cortes sin stock teórico conservan su operatoria. **Piezas trazables siempre exigen pieza disponible**, aunque el flag genérico esté habilitado.
- Adaptar importador Excel **existente** para el nuevo atributo si corresponde, manteniendo plantillas anteriores compatibles y valor por defecto documentado.

## FUN-02 — Tipos de movimiento
- **Compra/recepción**: proveedor, comprobante/remito, fecha, ubicación destino, detalle de productos y cantidades; ingreso solo al aprobar.
- **Transferencia/remito**: origen, destino, fecha, detalle enviado; operación **no en línea**, con conciliación posterior.
- **Ajuste**: +/- cantidad, motivo, usuario, fecha y documento.
- **Venta**: egreso según regla del artículo; **producción**: egresos/ingresos según orden cerrada.
- Cada movimiento con referencia a documento origen, sin crear dobles movimientos por reintentos.

### Transferencias entre carnicerías
1. Origen emite remito con cantidades despachadas.
2. Destino selecciona remito y realiza **lectura masiva de códigos**, con carga manual alternativa.
3. Grilla acumula cantidades/piezas y muestra `enviado / recibido / diferencia`.
4. Antes de aprobar, todo queda en estado de recepción pendiente, **sin incrementar stock disponible**.
5. Operador aprueba la recepción; recién entonces ingresan cantidades **realmente recibidas**.
6. Se admite aprobación con faltantes/sobrantes, registrando diferencia auditada para conciliación posterior, sin bloqueo.
7. Pieza trazable: validar código único y prevenir recepción duplicada; registrar referencia al remito y origen.
8. Registrar usuario aprobador, fecha/hora y evidencia de diferencias; asegurar que el mismo remito/recepción no impacte stock dos veces.
- Ejemplo: despachado 50,000 kg, recibido 49,500 kg → ingresar 49,500 kg; diferencia -0,500 kg auditada.
- **Pendiente técnico:** modelar contablemente stock en tránsito y tratamiento de diferencias en origen sin suponer reglas no aprobadas. Elevar propuesta al PO durante H0/H4.

## FUN-05 — Compras con embalajes y conversión
- Cargar/leer artículos individuales y **códigos de embalaje** durante recepción de compra; cada presentación tiene equivalencia definida a unidad de stock.
- Ejemplo: caja de seis vinos escaneada 1 vez → 6 botellas; 3 cajas → 18 botellas; agregar 2 sueltas → 20 unidades.
- Mostrar y persistir presentación original, factor de conversión, cantidad de embalajes y unidades equivalentes.
- Validar que presentación esté vinculada al artículo correcto; no confundir código de embalaje con código alternativo de unidad.
- Ingreso solo tras revisión y aprobación de recepción; prevenir doble aplicación.
- **NO extender la venta a cajas/embalajes**: el POS sigue vendiendo unidades con operatoria existente.

## FUN-03 — Consulta histórica de stock
- Filtros período, artículo, categoría, depósito/carnicería, tipo de movimiento.
- Para artículos con existencias: saldo inicial + compras/entradas + transferencias recibidas - ventas/salidas - transferencias enviadas +/- ajustes = saldo final.
- Drilldown a movimiento y documento origen; cantidades con unidades/precisión correctas.
- Para cortes comerciales sin stock teórico, **no inventar saldos por SKU**; mostrar inventarios físicos y movimientos/masa donde corresponda.

## FUN-04 — Inventario físico
- Inventario por fecha y depósito/carnicería; cargar cantidades reales; comparar con sistema **solo para artículos que manejen saldo teórico**.
- Revisar diferencias antes de generar ajustes; guardar motivo, responsable, fecha y documento.
- Permitir balance físico de masa de cortes comerciales/agrupadores según modelo acordado, sin exigir asociación por media res ni rendimientos teóricos fijos.
- Diseñar aprobación de ajustes de forma consistente con permisos existentes; si no está definida, presentar alternativa al PO antes de codificar.

## BUG-06 — Integridad de piezas trazables
- Validar existencia y disponibilidad de pieza al vender o consumir en producción; registrar egreso con documento.
- Bloquear doble venta, doble consumo y carreras entre cajas/producción con garantías transaccionales del sistema real.
- Conservar historial y datos de origen después del egreso.
- No identificar pieza solo por peso; soportar códigos de barras con formatos existentes y ampliaciones justificadas por casos reales.

## PEND-01 / PEND-02 — Balanzas (NO implementar ahora)
- Actualización de precios/PLU en balanzas: **en construcción**, requiere estudio de hardware/protocolos.
- Lectura de ticket agrupado de múltiples productos: **en construcción**, requiere validación de hardware/protocolos.
- No convertir estas ideas en requisitos de desarrollo obligatorio ni bloquear entregas de stock.
