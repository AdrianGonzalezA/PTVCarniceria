# QA — Escenarios mínimos y evidencias por entrega

## Regla de ejecución
Antes de cada bloque: tests base y captura del comportamiento actual. Después: pruebas unitarias, integración, E2E y regresión; reportar casos OK/fallidos, evidencia y riesgos. Nunca marcar aceptado sin ejecución real.

| ID | Prueba obligatoria | Resultado esperado |
|---|---|---|
| MEJ-00 | Turno previo 48.000, cajero declara fondo 18.000 | Apertura registra 18.000 y muestra 48.000 solo informativo |
| BUG-01 | Nueva categoría con POS abierto en dos cajas | Aparece sin reinicio |
| BUG-02 | Buscar artículo por descripción, interno, principal y dos alternativos en cada módulo | Mismo artículo sin duplicados |
| BUG-03 | $ 12.345,67 y 1,350 kg en entradas, listas, reportes, impresión | Formato coherente y precisión conservada |
| MEJ-01 | Crear artículo sin costo | Alta exitosa, BD intacta |
| MEJ-02 | Consumidor Final; CUIT local completo; incompleto; nuevo; inválido; ARCA no disponible | Selección fiscal correcta, consulta solo necesaria, error seguro |
| BUG-05 | Ítems con IVA 10,5% y 21%, pesos 2,235 kg, diferencias de centavos | Redondeo por renglón, totales conciliados con comprobante y ARCA |
| MEJ-03 | Efectivo + tarjeta + cta cte, distintos importes | Grilla individual, saldo existente reutilizado, no ejecución antes de confirmar |
| MEJ-03 | Primer pago electrónico aprobado, segundo rechazado | Wizard permanece, aprobado no se repite, rechazado reemplazable |
| MEJ-03 | Timeout/estado desconocido en pasarela y reintento | Consultar estado, no duplicar cobro |
| MEJ-03 | Cheque, tarjeta manual, transferencia y cta cte | Datos particulares persistidos y auditables |
| MEJ-04 | Retirar cheque y efectivo durante turno | Movimiento con usuario, instrumento, fecha y caja |
| MEJ-05 | Cierre y reimpresión; filtro histórico caja/cajero/fecha | Reporte fiel, sin alterar historial |
| MEJ-06 | Consultar turno en curso | Sin cierre ni cambios |
| BUG-04 | Cambiar precio con dos cajas abiertas y una venta en curso | Nueva selección actualizada; ítem ya cargado estable |
| MEJ-07 | Abrir diálogo numérico con valor 1 | Foco y selección; nuevo número reemplaza 1 |
| MEJ-08 | Filtrar factura A/B/C en consulta actual | Resultados filtrados sin duplicar consulta |
| MEJ-09 | Artículo común con/sin venta negativa; pieza trazable sin stock | Solo se permite según reglas y tipo |
| FUN-01 | Período con IVA mixto, exentos, notas si existen y exportación | Totales e histórico conciliados, permisos admin |
| FUN-02 | Remito 50,000 kg, recepción 49,500 kg y aprobación | Ingreso 49,500; diferencia -0,500 auditada |
| FUN-02 | Escaneo repetido y doble clic de aprobación | No duplica piezas ni stock |
| FUN-05 | 3 cajas x6 + 2 botellas | 20 unidades al aprobar, no modifica venta por unidad |
| FUN-03 | Compras, ventas, transferencias y ajustes de un período | Kardex y saldos correctos |
| FUN-04 | Inventario con diferencia y corte comercial sin saldo teórico | Ajuste auditable sin inventar stock por corte |
| BUG-06 | Dos cajas intentan vender la misma pieza simultáneamente | Una sola salida válida |
| PROD-01 | Producción n entradas → n salidas, merma, etiquetas y cierre | Balance registrado, trazables disponibles, original inmutable |

## Pruebas de regresión que NO pueden fallar
- Venta de carne por peso y venta de productos por unidad.
- Gestión existente de caja física y turnos.
- ABM de códigos de barras y búsqueda por descripción.
- Importación Excel existente y compatibilidad de plantillas.
- Saldo pendiente ya mostrado en pagos combinados.
- Cuenta corriente actual adaptada sin alterar su saldo contable.
- Impresión y autorización fiscal existentes.

## Evidencias por historia
- Matriz de casos con ID, datos, resultado esperado, resultado real y ambiente.
- Captura/video del flujo UI si aplica, test automatizado, logs sanitizados, conciliación de importes y movimientos.
- Prueba de permisos por rol y operación concurrente donde aplique.
- Resultado de migración en copia de datos y plan de rollback.
- Lista explícita de pruebas no ejecutadas y motivo (p. ej. falta hardware o credenciales de homologación).
