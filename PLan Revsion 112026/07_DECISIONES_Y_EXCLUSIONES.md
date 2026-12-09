# Registro de decisiones, exclusiones y asuntos por resolver

## Aprobado
- Caja/turno existentes: preservar operatoria. Apertura muestra saldo anterior informativo y permite fondo inicial distinto.
- Todas las búsquedas de artículos deben reconocer códigos interno, principal y alternativos; ABM de códigos ya existe.
- Moneda 2 decimales, peso kg 3; foco contextual y selección numérica en todas las pantallas.
- Costo oculto en alta, sin quitar campo BD ni hacerlo obligatorio.
- Cliente se selecciona en cobro: Consumidor Final / Otro; CUIT `##-########-#`; primero BD local y ARCA para faltantes; comprobantes válidos según fiscalidad.
- Redondeo monetario **por renglón a dos decimales y luego sumatoria**; probar y ajustar.
- Wizard de medios con grilla de pagos preparados; ejecución al confirmar, conservación de aprobados ante rechazo; datos completos de cada instrumento; cta cte combinable.
- Retiros de valores; cierre y consulta de turno; reporte en pantalla, impresión, reimpresión e historial; revisar lo ya desarrollado.
- Libro IVA Ventas independiente en Administrar → Negocio, solo admin, exportable Excel; consulta operativa existente solo recibe filtro por tipo.
- Stock bajo Administrar → Negocio → Gestión de Stock: compras, remitos, transferencias, ajustes, consulta, inventario físico.
- Transferencia no en línea; lectura masiva y carga manual, conciliación de remito, ingreso **solo al aprobar**, aceptar diferencias auditadas.
- Compras: embalaje con equivalencia a unidades de stock (caja x6); **no extender conversión a ventas**.
- Artículos con flag venta sin stock en Administrar → Configuración → Artículos; piezas trazables siempre requieren disponibilidad.
- Producción separada en backoffice con rol propio, sin recetas, sin vínculo pieza a pieza, sin umbral de merma; cerrada inmutable, correcciones con nueva producción.

## Ya desarrollado: no reimplementar
- Venta de carne por peso; venta de productos por unidad.
- Identificación de cajas y turnos, cuya operatoria no se modifica.
- Alta/edición de códigos de barras principal y alternativos.
- Importación masiva de artículos Excel (adaptar solo si nuevas configuraciones lo requieren).
- Saldo restante de cobros mixtos.
- Cuenta corriente como circuito de negocio (integrar al wizard, no rehacer).

## Fuera de alcance / en construcción
- Exportación de listas de precios a Excel: **afuera por ahora**.
- Rediseño independiente de recuperación de facturación ARCA fallida: **desestimado por solapamiento con MEJ-02**.
- Actualización remota de precios/PLU en balanzas: en construcción, requiere hardware.
- Ticket agrupado de balanza con un código para varios artículos: en construcción, requiere hardware.
- Venta de caja/embalaje por conversión: **no**; conversión solo en ingresos.
- Reingeniería de cajas/turnos: **prohibida sin nueva decisión**.
- Producción tomada de pasajes 137–167 del PDF: **no usar** como fuente; aplicar decisiones directas del PO.

## Cuestiones técnicas o de negocio por definir al revisar código
1. Valor predeterminado del flag `Permitir venta sin stock` para artículos existentes y nuevos; preservar comportamiento actual hasta decisión.
2. Estado y ajuste contable del **stock en tránsito** en transferencias y faltantes auditados; no inventar automáticamente ajustes en origen.
3. Política de redondeo exacta en casos de empate, validada contra reglas fiscales e integración ARCA.
4. Contratos de pasarelas: autorización, captura, cancelación, consulta de estado, reintento y conciliación; no suponer capacidades uniformes.
5. Alcance de roles para aprobación de ingresos e inventarios, más allá del acceso general administrador.
6. Formato de etiquetas y protocolos de balanza/impresora que realmente estén homologados.
7. Campos mínimos que devuelve el servicio ARCA **ya integrado**, y caducidad/actualización de información fiscal.
8. Manejo de múltiples sucursales, depósitos y listas de precios según implementación real.

**Regla:** dudas abiertas se documentan y elevan al PO en el checkpoint correspondiente; no bloquear todo el trabajo si pueden aislarse.
