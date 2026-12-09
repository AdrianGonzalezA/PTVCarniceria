# H0 — Inventario del producto y análisis de brechas

**No implementar hasta completar y aprobar este documento con evidencias del repositorio.**

## 1. Recorrido técnico obligatorio
- Identificar estructura de proyectos, módulos Angular/Electron, rutas, componentes, roles, permisos, persistencia, APIs, integraciones ARCA/pasarelas/balanzas, impresión, tests y scripts de despliegue.
- Mapear pantallas: POS venta, cobro, apertura/cierre/consulta turno, administración de artículos, lista de precios, comprobantes, Libro IVA (si existe), stock, transferencias, compras, inventario, producción (si existe).
- Para cada requerimiento, registrar ubicación exacta y evidencia: archivo/ruta, clase, endpoint, entidad/tabla, test, captura o secuencia de reproducción.
- Identificar modelo de importación Excel, códigos principal/alternativos, presentaciones de compra, trazabilidad por pieza y stock negativo.
- Verificar que cambios y migraciones sean compatibles con datos existentes y con cajas abiertas; registrar plan de despliegue y rollback.

## 2. Matriz de brechas (completar tras inspección)
| ID | Pedido / situación | Clasificación | Situación conocida por PO | Evidencia a obtener |
|---|---|---|---|---|
| MEJ-00 | Apertura: saldo anterior informativo; fondo inicial editable | Mejora | Aprobada | Flujo actual y validaciones |
| BUG-01 | Refresco de categorías sin reiniciar POS | Posible bug | No funciona correctamente | Reproducción en dos cajas |
| BUG-02 | Búsqueda por código interno, principal y todos los alternativos en todas las búsquedas | Posible bug transversal | ABM códigos ya existe | Inventario de búsquedas |
| BUG-03 | Formato AR: moneda 2 decimales, kg 3; cálculos coherentes | Posible bug transversal | Revisar todo | Inventario de formateadores |
| MEJ-01 | Ocultar costo en alta de artículo, no exigirlo ni borrar columna | Mejora | Aprobada | Alta/importación/validaciones |
| MEJ-02 | Cliente en cobro, consulta CUIT local/ARCA, comprobantes válidos | Mejora | Aprobada | Servicios ARCA y clientes existentes |
| MEJ-03 | Wizard gráfico de medios y grilla de pagos preparados | Mejora mayor | Aprobada | Modelo de pagos, idempotencia, dispositivos |
| MEJ-04 | Retiros de efectivo, cheques, cupones durante turno | Mejora | Aprobada | Movimientos y permisos existentes |
| MEJ-05 | Cierre, impresión, consulta/reimpresión e historial filtrable | Mejora | Revisar lo ya desarrollado | Reportes, consultas y plantillas |
| MEJ-06 | Vista de turno en curso desde POS, sin cerrar | Mejora | Aprobada | Resumen actual de caja |
| BUG-04 | Actualizar precios en cajas abiertas sin reiniciar | Posible bug | Aprobado revisar | Reproducción multi-caja |
| BUG-05 | Redondear importes por ítem a 2 decimales y luego sumar | Posible bug fiscal | Criterio aprobado, probar y ajustar | Comparar motor y ARCA |
| BUG-06 | Pieza trazable no puede salir dos veces ni sin disponibilidad | Posible bug de integridad | Regla aprobada | Concurrencia y transacciones |
| MEJ-07 | Foco al campo de acción; autoselección numérica | Mejora transversal | Aprobada | Inventario de formularios |
| MEJ-08 | Filtro por tipo de comprobante en consulta existente | Mejora | No crear nueva consulta | Filtros actuales |
| MEJ-09 | Permitir venta sin stock por artículo | Mejora | Aprobada | Configuración y reglas actuales |
| FUN-01 | Consulta independiente Libro IVA Ventas + Excel | Nueva capacidad | Aprobada | Datos fiscales históricos |
| FUN-02 | Compras/transferencias/remitos/ajustes diferenciados; conciliación | Nueva capacidad / mejora | Aprobada | Módulo stock existente |
| FUN-03 | Consulta histórica stock, movimientos y saldos | Nueva capacidad / mejora | Aprobada | Kardex existente |
| FUN-04 | Inventario físico y balance de masa | Nueva capacidad / mejora | Aprobada | Ajustes existentes |
| FUN-05 | Recepción compra: caja x6 → 6 unidades, no venta por caja | Nueva capacidad / mejora | Aprobada | Presentaciones y EAN |
| TRAZ-01 | Tipos de artículo y trazabilidad por pieza | Validación/ampliación | Definiciones directas PO | Esquema de existencias |
| PROD-01 | Producción backoffice, cierre, insumos, salidas, merma | Nueva feature | Definiciones directas PO | Existencia de módulo |
| PEND-01 | Actualizar precios/PLU en balanzas | En construcción | No comprometer implementación | Compatibilidad hardware |
| PEND-02 | Leer ticket agrupado de balanza | En construcción | No comprometer implementación | Compatibilidad hardware |

## 3. Funciones existentes que no deben rehacerse
- Venta de carne por peso manual o balanza según implementación actual.
- Venta de productos por unidad.
- Identificación de cajas físicas y turnos; **no modificar la operatoria actual**.
- ABM de código de barras principal y alternativos.
- Importador Excel de artículos (solo adecuarlo a nuevos campos si corresponde).
- Visualización del saldo restante en pagos combinados (ya funciona).
- Gestión de cuenta corriente existente: reutilizar en wizard.

## 4. Formato de salida de H0
Por cada ID: `Estado observado | Evidencia (archivo/ruta y test) | Brecha | Riesgo | Dependencias | Archivos propuestos | Migración sí/no | Pruebas | Estimación relativa | Pregunta al PO`.

Cerrar con una propuesta de orden de implementación y una lista corta de bloqueos. No codificar ni alterar esquema antes de aprobación.
