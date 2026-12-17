# Backlog vigente · 09/12/2026

Reconciliado con funcionalidades actuales y planes históricos. Prioridad orientativa, sin fechas de entrega comprometidas. La demo es el viernes 11/12. Implementado no equivale a aceptado con el hardware del cliente.

## Antes de la demo

| Prioridad | Pendiente | Criterio de cierre |
|---|---|---|
| P0 | Reabrir el POS con la versión nativa nueva cuando el usuario cierre la ventana | Visor de factura y NC abre dentro del POS; no repetir CAE ni cobro |
| P0 | Ensayo del usuario: venta por peso/unidad, tickets A–D, cobro y comprobante | Una sola venta confirmada, importes y stock correctos |
| P0 | Devolución de una venta autorizada y finalización | NC visible, reintegro registrado una sola vez y reposición según elección |
| P0 | Reimpresión desde Administración | Copia con número/CAE original; sin movimiento nuevo de caja, stock ni emisión fiscal |
| P0 | Sugerencias y fechas | Búsqueda sin Enter, selección por teclado/ratón, lector de código operativo y día argentino |
| P0 | Balanza y QR del simulador; papel si se mostrará | Ensayo con los dispositivos y perfiles que se usarán |

## Para piloto y despliegue

| Prioridad | Capacidad pendiente | Estado actual / próximo paso |
|---|---|---|
| P1 | Facturación ARCA productiva | La instalación factura en homologación. Preparar configuración, credenciales, habilitación y aceptación productiva |
| P1 | Consulta de CUIT real separada de facturación | Configuración independiente desarrollada; falta cargar y comprobar el certificado productivo provisto por el titular |
| P1 | Reintegro Mercado Pago de extremo a extremo | Lógica y pruebas simuladas; comprobar sandbox, estados inciertos, cancelación y conciliación sin duplicación |
| P1 | Recuperación y conciliación de pagos | Existen consulta, cancelación e idempotencia; completar operación entre turnos/equipos y conciliador continuo |
| P1 | Instalación en varias PC | Instalador, servicios, red/HTTPS, persistencia de claves, backup y restauración comprobada; workshop de despliegue pendiente |
| P1 | Aceptación de hardware | Balanza, QR, impresora y controlador del cliente; simulación no certifica compatibilidad |
| P1 | Aceptación operativa de inventario/producción | Recorrido completo de recepción, piezas, transferencia, conteo y transformación con responsables del cliente |
| P2 | Envío de comprobantes por email | Se captura/edita email y pedido de copia; falta servicio de envío, estado y reintento |
| P2 | Cobro Clover | OAuth y dispositivos desarrollados; no existe cobro POS integrado listo |
| P2 | Cheques / ECHEQ | Registro manual disponible; faltan cartera, depósito, rechazo y circuito ECHEQ |
| P2 | Promociones y fidelización | Descuento fijo por ticket disponible; faltan promociones, fidelización y descuento por renglón |
| P2 | Crédito comercial avanzado | Cuenta corriente y saldo a favor disponibles; definir límites y políticas adicionales |
| P2 | Stock avanzado y ERP | Definir carga masiva de piezas, ubicaciones internas, anatomía/rendimientos y genealogía completa |
| P2 | Sincronización y operación desconectada | Central consulta en vivo; falta sincronización durable entre instalaciones y cobro offline |

## Ya desarrollado, conservar fuera del backlog de faltantes

Catálogo polirrubro, importación Excel con vista previa, listas y costos, siete categorías y PLU, caja y retiros, venta por peso/unidad y tickets, cobro mixto, cuenta corriente, clientes/contacto/consulta fiscal, impuestos y factura A/B de homologación, logos, devoluciones parciales/totales, NC y visor, reimpresión administrativa, historial/reportes, recepciones, transferencias, conteos y producción. Cada módulo conserva sus límites en el [inventario funcional](inventario-funcional-pos-2026-11-16.md).

Los checkbox antiguos de tasks son evidencia de su fecha: revisar implementación antes de reabrirlos. Referencias de planificación: tasks/despliegue-sucursal-todo.md, tasks/clover-multi-gateway-todo.md, tasks/central-business-view-todo.md y aceptación I24.


## Seguimiento migración La Rústica — 17/12/2026

- Completado: tenant RUSTICA/base propia, historial y catálogos locales migrados, usuarios conservados, tres cajas y Clover en Caja A; Torito demo sin integraciones compartidas. Ver guía de migración en documentacion/despliegue.
- Pendiente: recuperar detalle fiscal verificable de 10 comprobantes autorizados antiguos sin snapshot ya en Windows. Conservar registros/CAE; no reemitir ni inventar datos. Reimpresión completa pendiente para esos documentos.
- Pendiente de usuario: validación visual y física de cajas/periféricos luego del corte. Ensayo de restauración requerirá autorización de base aislada; ahora sólo TOC y datos verificados.
