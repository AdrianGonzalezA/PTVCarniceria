# POS Carnicerías — Plan incremental para Codex

**Estado:** plan funcional aprobado para iniciar diagnóstico técnico; no supone que se haya inspeccionado el repositorio. **Fecha:** 2026-11-02.

## Fuentes y precedencia
1. Decisiones expresas del PO en la revisión interactiva posterior a la transcripción: máxima prioridad.
2. Definiciones directas anteriores de este proyecto sobre stock, trazabilidad y producción: válidas donde no hayan sido sustituidas.
3. Transcripción `transcripcion_charla_pos.pdf`, exclusivamente pasajes 1–136 como insumo de revisión; **ignorar 137–167 como fuente de nuevos requisitos** porque reproducen una interacción posterior con el asistente.
4. Implementación real del repositorio: fuente de verdad para **qué existe**, no para alterar las decisiones funcionales. Cualquier contradicción se reporta al PO.

## Objetivo
Completar mejoras, corregir posibles bugs e implementar funcionalidades nuevas sin reescribir circuitos existentes. El producto es POS de carnicerías en Windows (Electron + Angular), con back office. Este plan no presupone estructura interna, servicios, BD, endpoints ni frameworks adicionales.

## Entregables de esta carpeta
- `01_INVENTARIO_Y_BRECHAS.md`: diagnóstico obligatorio y matriz de requerimientos.
- `02_PLAN_INCREMENTAL.md`: orden de ejecución, dependencias, checkpoints y entregables.
- `03_POS_COBROS_Y_CAJA.md`: especificación de pantallas, wizard, caja y comprobantes.
- `04_STOCK_TRAZABILIDAD_Y_COMPRAS.md`: stock, compras, remitos, inventario y trazabilidad.
- `05_PRODUCCION_BACKOFFICE.md`: módulo de producción separado, con decisiones directas del PO.
- `06_QA_Y_ACEPTACION.md`: pruebas, escenarios y evidencias.
- `07_DECISIONES_Y_EXCLUSIONES.md`: decisiones cerradas, pendientes y límites de alcance.
- `08_PROMPT_INICIAL_CODEX.md`: prompt para iniciar Codex sin implementación prematura.

## Mandatos para Codex
1. **Primera entrega = auditoría de código y brechas, no cambios.** Enumerar pantalla, ruta, componente, servicio, tablas/migraciones, tests existentes y evidencia de cada conclusión. No afirmar que algo falta sin buscarlo.
2. Antes de cada bloque, informar **existente / parcial / no existe / no verificable**. Reutilizar lo existente. No duplicar módulos, modelos ni endpoints.
3. Presentar plan de archivos a tocar, riesgos, migraciones, pruebas y mecanismo de rollback; solicitar aprobación antes de modificar arquitectura o datos sensibles.
4. Implementar en incrementos pequeños con tests y demostración; preservar comportamiento actual de cajas, turnos, venta por peso, venta por unidad, códigos alternativos e importador Excel.
5. Los requerimientos 'posible bug' son **hipótesis de diagnóstico**, no orden de reescritura.
6. **No inventar normativa ARCA, reglas fiscales, protocolos de balanzas, interfaces de pasarelas ni esquemas del ERP.** Consultar al PO para decisiones de arquitectura o dudas de negocio.
7. Registrar cada cambio y evidencia de aceptación. No avanzar a la siguiente etapa con pruebas críticas fallidas.

## Nomenclatura
`BUG` = verificar y corregir si aplica; `MEJ` = mejora de circuito existente; `FUN` = nueva capacidad funcional sujeta a análisis de brechas; `PEND` = fuera de implementación hasta nueva autorización.

## Rutas funcionales confirmadas
- **Administrar → Negocio → Gestión de Stock**: compras, transferencias/remitos, ajustes, consultas históricas, inventario físico.
- **Administrar → Configuración → Artículos**: opción de permitir venta sin stock.
- **Administrar → Negocio**: consulta Libro IVA Ventas, acceso exclusivo administrador; determinar submenú exacto en el diagnóstico.
- Producción: back office con interfaz y rol específicos, **no** pantalla de venta.

## Hitos de aprobación
H0 diagnóstico; H1 correcciones transversales; H2 fiscal/cobro; H3 caja; H4 stock; H5 trazabilidad; H6 producción; H7 regresión integral y piloto. Las dependencias concretas se ajustarán tras H0.
