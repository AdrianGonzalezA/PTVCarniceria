# PROD-01 — Producción y transformación (backoffice)

**Fuente normativa funcional:** definiciones directas del PO en conversación, **NO** pasajes 137–167 del PDF. Esta es una feature distinta del POS de caja. No iniciar implementación hasta validar brechas de stock/trazabilidad y aprobar diseño mínimo.

## Alcance
- Rol **Producción**, interfaz propia en backoffice; vendedor/carnicero y administrador son roles distintos. Respetar permisos y separación de funciones.
- Producción de apertura/cierre en el momento: se crea, se ingresan insumos y productos obtenidos, se controla balance y se cierra.
- **Abierta:** editable. **Cerrada:** inmutable. Correcciones posteriores mediante **nueva producción** de tipo `Correcciones`, preservando historia.
- Tipos de producción configurables mediante ABM de **clasificadores**, no recetas ni rendimientos obligatorios.

## Entradas
- n insumos por orden: piezas trazables individuales o cantidades de artículos no trazables.
- Piezas trazables deben existir y estar disponibles; al confirmar cierre se consumen, sin reutilización.
- Insumos sin trazabilidad individual pueden consumirse sin bloqueo por stock negativo, según regla de este módulo aprobada por PO; revisar consistencia con configuración genérica de artículos y elevar conflictos.
- Origen puede ser proveedor/frigorífico o elaboración previa desde media/cuarto de res.

## Salidas
- n productos por tipo; sin genealogía 1:1 entre bolsa de entrada y pieza de salida. **Trazabilidad a nivel orden/lote**, más identificación individual de salidas trazables.
- Salidas trazables: cada pieza requiere **ID único, peso individual real y etiqueta con código de barras** antes del cierre; no basta declarar kilos totales.
- Salidas no trazables: registrar cantidades/kilos por producto.
- Al cerrar, productos resultantes quedan disponibles para venta conforme a su modelo de stock, sin paso adicional de habilitación.

## Balance de masa y merma
- Mostrar masa total ingresada, masa total obtenida, diferencia y merma por tipo/clasificador (milanesa, hamburguesa, desarme, correcciones, etc. según catálogo aprobado).
- Registrar diferencias tanto positivas como negativas; **no aplicar tolerancia máxima ni bloquear cierre por merma**. Sí exigir datos estructuralmente válidos y disponibilidad de trazables.
- No imponer rendimientos fijos por corte ni stock teórico de cada corte comercial.

## Ejemplos de aceptación
1. Ingresan varias bolsas/piezas de carne y se obtienen bandejas de milanesas trazables + milanesas a granel no trazables; registrar pesos y balance a nivel orden, no vínculo 1:1.
2. Lomo completo → lomo limpio, cordón, cabeza; trazables cuando aplique; múltiples salidas.
3. Pan rallado en bolsa de 10 kg (artículo por unidad) y a granel (artículo por peso): conversión mediante producción, **no** venta de caja por equivalencia.
4. Pieza trazable ya vendida o consumida: rechazar ingreso a nueva producción.
5. Producción abierta: editar; cerrada: no editar; corrección con nueva producción de tipo Correcciones.
6. Producción con diferencia de masa elevada: registrar merma y permitir cierre, sin umbral arbitrario.

## Dependencias y controles
- Reutilizar modelo de movimientos stock, códigos de barras, impresión y balanzas si existen. Entrada manual de peso debe estar contemplada; conexión a balanza de producción solo donde hardware esté disponible y validado.
- Cierre transaccional: consumir entradas, generar salidas, registrar merma y estados de piezas como una operación consistente o con recuperación definida.
- Registrar usuario, fechas, orden, insumos, salidas, movimientos, merma, etiquetas y eventos de auditoría.
- Si la implementación existente no soporta alguna regla, presentar alternativas con impactos antes de migrar datos.
