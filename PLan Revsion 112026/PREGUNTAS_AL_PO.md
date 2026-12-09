# H0/post-H0 — Registro de decisiones del PO

Fecha de consolidación: 02/11/2026. Fuente: `DECISIONES_PO_H0.md`, contrastada con los cuatro entregables H0 y el código de `feature/ui-v2`. Las respuestas **definen requisitos, no autorizan programar, migrar ni modificar datos**. `INSTRUCCION_CODEX_POST_H0.md` indica 16 decisiones cerradas y una aclaración acotada de Q1. El encabezado de `DECISIONES_PO_H0.md` dice «17/17 preguntas resueltas», pero su Q1 y su sección final dejan expresamente abierto el filtro del cierre anterior: registramos esa discrepancia textual sin asumir una respuesta.

## Trazabilidad de las 17 respuestas

| Ref. | ID de la matriz | Estado | Decisión vigente y contraste con el código |
| --- | --- | --- | --- |
| Q1 | MEJ-00 | **Aclaración pendiente** | Turno = caja física + cajero; mostrar saldo del cierre anterior y cajero que cerró; nuevo fondo independiente y editable. `CashierShiftEndpoints.GetLastClosedAsync` filtra por caja **y el mismo cajero**; falta definir el filtro requerido. |
| Q2 | BUG-02 | Cerrada | Código interno = `CatalogProduct.Code`; no crear campo. Reutilizar códigos alternativos (`AdminProductCodeEndpoints`) y ampliar las búsquedas incompletas de precios/stock. |
| Q3 | BUG-03, MEJ-07 | Cerrada | Entrada con coma o punto decimal y desambiguación de miles; es-AR dinero 2, kg 3 con ceros finales; seleccionar contenido numérico al foco. Ya existe locale es-AR y formato parcial en POS. |
| Q4 | MEJ-01 | Cerrada | Costo desconocido `NULL`, jamás cero implícito; alta e importación sin costo; venta permitida; primera información posterior abre vigencia. Hoy `CatalogProduct.Cost`, API, XLSX y `CK_products_cost_positive` exigen valor positivo. |
| Q5 | MEJ-02 | Cerrada | Consultar ficha local primero; ARCA autorizada si falta/incompleta; ante indisponibilidad permitir carga manual con validaciones fiscales antes de emitir. Reutilizar clientes, selector fiscal y emisión existentes. |
| Q6 | MEJ-03 | Cerrada | Iniciar cargos electrónicos tras confirmación final del proceso de pago; aprobado+rechazado conserva el aprobado y deja venta pendiente por saldo; resultado desconocido se consulta al proveedor antes de reintentar; auditar. Hoy MP se inicia antes de `confirmSale`. |
| Q7 | MEJ-04, FUN-02, FUN-04 | Cerrada | Admin autoriza retiros extraordinarios, ajustes y diferencias de recepción/transferencia; cajero conserva operaciones ordinarias. Auditar solicitante, autorizador, fecha/hora y motivo. El permiso general `inventory.stock.manage` y el ajuste directo actuales no representan esa aprobación. |
| Q8 | MEJ-05, MEJ-06 | Cerrada | Reporte de cierre en pantalla; impresión automática si la caja tiene impresora; PDF al cerrar y desde historial, reimpresión; caja, cajero, apertura, ingresos por medio, retiros, diferencias, entrega/recepción y espacios de firmas. Ya existen cierre y listado histórico. |
| Q9 | BUG-05 | Cerrada | Conservar `AwayFromZero`, redondear cada línea a 2 y sumar. Código y pruebas focalizadas H0 ya cumplen; agregar verificación de IVA/ARCA/formatos sin recalcular históricos. |
| Q10 | BUG-06, TRAZ-01 | Cerrada | Reserva exclusiva al añadir pieza al borrador; liberar al cancelar, vender al confirmar; bloqueo frente a otra caja/producción y recuperación tras cierre inesperado. Hoy hay comprobación por consulta y reserva de cantidad, pero no estado/índice exclusivo de borrador para pieza. |
| Q11 | MEJ-09 | Cerrada | «Permitir venta sin stock» = Sí por defecto para existentes, nuevos e importados; admin puede fijar No; saldo común puede ser negativo y regularizarse con movimientos. Pieza trazable única exige disponibilidad. La reserva y CHECK actuales bloquean negativo. |
| Q12 | FUN-01 | Cerrada | Snapshot fiscal inmutable para nuevas emisiones, históricos incompletos visibles como pendientes/revisión, Excel separa completos/incompletos. Jamás completar retrospectivamente con reglas actuales. Ya existen snapshots parciales y `taxSnapshotStatus`. |
| Q13 | FUN-02 | Cerrada | Despacho confirmado descuenta origen definitivamente, sin depósito/estado en tránsito; recepción aprobada ingresa solo lo efectivamente recibido; diferencia documentada sin bloquear, resuelta por admin. Sustituye la duda sobre tránsito de `04_STOCK_TRAZABILIDAD_Y_COMPRAS.md`. |
| Q14 | FUN-04 | Cerrada | Usuario autorizado cuenta; solo admin aprueba ajuste; auditar cantidades, diferencia, ejecutor y aprobador. Balance de masa físico, sin stock teórico por corte anatómico. Reutilizar ajuste/ledger, que hoy carecen de sesión de conteo y aprobación. |
| Q15 | FUN-05 | Cerrada en lo funcional | Equivalencia por artículo+presentación común a proveedores/sucursales; varios códigos de bulto; convertir solo al recibir. Reutilizar infraestructura de códigos alternativos, distinguiendo **uso de bulto** del código alternativo de unidad que el POS busca hoy. Diseño de esa distinción sujeto a revisión arquitectónica del PO antes del incremento. |
| Q16 | TRAZ-01, BUG-06 | Cerrada | Estados Disponible/Reservada/Vendida/Transferida/Consumida; reserva bloquea otras operaciones; solo admin libera manualmente una bloqueada, con auditoría; preservar ID/peso/origen. `InventoryPiece` aún no tiene estado. |
| Q17 | PROD-01 | Cerrada | Módulo Producción dentro del Angular administrativo, rol Producción; múltiples entradas/salidas; insumos comunes pueden quedar negativos aun con venta sin stock desactivada, trazables requieren disponibilidad; masa/mermas, diferencia no bloqueante, cierre inmutable y corrección como nueva operación. Fuente vigente: `05_PRODUCCION_BACKOFFICE.md`; no usar pasajes 137–167 de la transcripción. |

## Única aclaración funcional pendiente: Q1

**Pregunta al PO:** al mostrar «último cierre anterior» para una caja física, ¿se toma el último cierre de **esa caja sin importar quién lo cerró**, o el último cierre de **esa caja por el mismo cajero** que abre el nuevo turno? El endpoint actual aplica caja+cajero. La identificación del cajero anterior y la independencia del fondo inicial ya están aprobadas. MEJ-00 puede esperar esta respuesta sin bloquear otros incrementos.

## Tensiones de implementación y precedencia

1. **Q15 y códigos:** `04_STOCK_TRAZABILIDAD_Y_COMPRAS.md` advierte no confundir código de embalaje con alternativo de unidad; Q15 pide aprovechar los alternativos. Se concilian reutilizando el subsistema, pero los códigos de bulto necesitarán un alcance distinguible para recepción y no deberán convertir ventas. No se selecciona aquí una estructura de datos; presentar alternativas al PO antes de tocar catálogo/esquema.
2. **Q13 y tránsito:** el texto original dejaba en estudio el stock en tránsito; Q13 lo descarta explícitamente. El plan actualizado sigue Q13 y no propone depósito/estado en tránsito.
3. **Q11 y Q17:** el permiso de venta negativa por artículo y la excepción de consumo negativo en producción son reglas distintas. El saldo común necesita un modelo compatible con ambas; pieza trazable nunca pasa a negativo. Revisar diseño con PO antes de migración.
4. **Q7 y operador actual:** el permiso de ajuste vigente no equivale a aprobación de admin. La transición debe mantener el ajuste registrado y su historial sin permitir nuevas aprobaciones sensibles a un rol no autorizado.
5. **Arquitectura:** las respuestas funcionales no autorizan por sí solas el diseño de nuevas entidades, contratos externos, permisos o topología. Elevar cada diseño pertinente al PO junto al incremento; ninguna decisión adicional se presume por silencio.

PEND-01 y PEND-02 siguen en construcción y fuera del plan ejecutable; no se solicita definición de hardware. Se mantiene una única base de aplicación de desarrollo: `carnicerias_test_visual` en Docker `:55433`.
