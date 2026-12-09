# Roadmap incremental de ejecución

Las etapas son una **secuencia sugerida**, no una autorización para reestructurar la solución. Ajustar según H0.

## H0 — Diagnóstico (obligatorio, sin cambios)
Inventario y brechas (`01_...`), mapa de dependencias, riesgos de migración, plan de rollback, pruebas base. **Gate:** aprobación del PO.

## H1 — Correcciones de bajo acoplamiento
- BUG-02: búsquedas por códigos en todos los selectores de artículos.
- BUG-03: formatos moneda/kg y separación entre formato y precisión.
- MEJ-07: foco contextual y autoselección de campos numéricos.
- MEJ-01: ocultar costo en alta sin romper validaciones, API ni BD.
- MEJ-08: filtro de tipo en consulta existente.
- BUG-01 y BUG-04: reproducir refresco de categorías y precios; corregir sin reiniciar cajas; respetar precio de venta en curso.
- MEJ-09: flag por artículo de venta sin stock, excepción trazables.
- Importador Excel: verificar compatibilidad con nuevos atributos, actualizar plantilla/importación solo si aplica.
**Gate:** regresión de venta por peso/unidad, búsqueda, precio y altas/importaciones.

## H2 — Fiscal y cobros (separar internamente por entregas)
**H2A:** MEJ-02 cliente en cobro, CUIT local → completitud → ARCA; tipos de comprobante habilitados. Reusar integración y validaciones existentes. **H2B:** BUG-05 cálculo por renglón, pruebas de redondeo e IVA mixto; evitar alterar facturación histórica. **H2C:** MEJ-03 wizard gráfico de pagos y grilla; estados preparados/aprobados/rechazados/pendientes; cuenta corriente, cheques, tarjetas, transferencias, efectivo, pasarelas. Integrar pagos reales solo con contrato y pruebas del proveedor. **H2D:** FUN-01 Libro IVA Ventas en Administrar → Negocio; exportación Excel; sin duplicar consulta operativa.
**Gate:** pruebas de pagos mixtos, rechazo parcial, idempotencia, ARCA y conciliación de importes.

## H3 — Caja y turnos, sin cambiar su operatoria
MEJ-00 apertura (saldo previo informativo y fondo inicial editable); MEJ-04 retiros de valores; MEJ-06 turno en curso; MEJ-05 cierre, rendición, impresión, consulta histórica, reimpresión y filtros. Reutilizar identificación actual de cajas/turnos. **Gate:** arqueo por instrumentos, retiros, cierre y traspaso entre turnos.

## H4 — Gestión de Stock
Bajo `Administrar → Negocio → Gestión de Stock`: FUN-02 circuitos diferenciados; remitos, lectura masiva y conciliación con aprobación; FUN-05 embalajes de compra y conversión a unidades; FUN-03 kardex/consulta histórica; FUN-04 inventario físico y ajustes. **Gate:** saldo inicial + entradas - salidas +/- ajustes, diferencias auditadas, sin doble ingreso.

## H5 — Trazabilidad y protección de stock
TRAZ-01 modelos de artículo; BUG-06 unicidad/disponibilidad y concurrencia; ingresos de piezas compradas, salida por venta o producción, historial inmutable de movimientos. Integración con H4. **Gate:** prueba de doble venta/doble consumo concurrente y lectura de piezas.

## H6 — Producción en backoffice
PROD-01 rol y pantalla específica; órdenes abiertas editables y cerradas inmutables; insumos/salidas múltiples; piezas trazables individualizadas y etiquetadas; merma; correcciones mediante nueva producción. No exigir genealogía pieza a pieza ni recetas. **Gate:** balance de masa y disponibilidad inmediata al cierre, con pruebas transaccionales.

## H7 — Integración y piloto
Pruebas E2E con al menos dos cajas, backoffice, pagos simulados/homologación, ARCA en ambiente disponible, impresora y lector; migraciones en copia de datos; capacitación, observabilidad, rollback, reporte de pendientes.

## Cadencia por incremento
1. Diagnóstico focal y evidencia.
2. Diseño de mínimo cambio + contratos + migraciones (si aplican).
3. Aprobación PO para cambios de arquitectura, datos o flujos sensibles.
4. Implementación con tests unitarios/integración/E2E.
5. Demostración del flujo y registro de resultados.
6. Entrega de changelog y checklist de regresión; siguiente incremento solo con gate aprobado.

## Dependencias y alertas
- El wizard de pagos depende de identificar integraciones reales y semántica de autorización/captura/anulación. **No existe atomicidad garantizada entre pasarelas distintas**.
- Libro IVA y comprobantes dependen de persistir valores fiscales históricos; consultar normativa vigente con fuentes oficiales antes de cambios regulatorios.
- Transferencias, compras, inventario y producción comparten motor de movimientos: centralizar reglas sin reescribir interfaces ya estables.
- Producción requiere primero consistencia de stock trazable y disponibilidad por pieza.
- Balanzas PEND-01/02 quedan fuera de la ruta crítica.
