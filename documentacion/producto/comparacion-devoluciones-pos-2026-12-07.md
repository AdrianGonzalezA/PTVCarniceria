# Cancelaciones, devoluciones y reintegros: comparación de POS

Investigación del 07/12/2026. Fuentes oficiales de Odoo 19.0 y Shopify POS. Es una referencia funcional para completar RF-18; las propuestas siguientes no están implementadas ni aprobadas como alcance.

## Odoo

Desde una venta pagada, el cajero selecciona productos y cantidades, inicia la devolución y elige un medio de reintegro. Puede ofrecer tarjeta regalo en lugar de devolver dinero. La validación genera un comprobante de crédito vinculado al original. En Contabilidad también permite partir de una factura y crear una nota parcial; registrar el pago devuelto y validar el retorno físico son acciones diferenciadas. Estas descripciones generales no acreditan una integración fiscal argentina específica.

Fuentes: [devolución en POS](https://www.odoo.com/documentation/19.0/applications/sales/point_of_sale/use.html) y [notas de crédito contables](https://www.odoo.com/documentation/19.0/applications/finance/accounting/customer_invoices/credit_notes.html).

La solicitud de pago en una terminal tiene una acción Cancelar. Para pagos online, distingue autorización de captura: puede liberar una autorización o reembolsar un cobro si el adaptador lo soporta. La disponibilidad total/parcial depende del proveedor; no se extiende automáticamente a todos los medios ni al POS por existir en pagos online.

Fuentes: [terminales POS](https://www.odoo.com/documentation/19.0/applications/sales/point_of_sale/payment_methods/terminals.html) y [proveedores online](https://www.odoo.com/documentation/19.0/applications/finance/payment_acquirers.html).

## Shopify POS

Parte del pedido, selecciona artículos y cantidades y permite reintegro total o parcial, incluso dividido entre medios. Cada medio tiene como límite lo cobrado por él. El reingreso al inventario se decide por artículo y ubicación. Tiene permisos específicos para devoluciones y para administrar reposición, y permite exigir motivo.

Fuente: [devoluciones y reembolsos](https://help.shopify.com/en/manual/sell-in-person/shopify-pos/order-management/complete-refund-orders).

En POS Pro con Shopify Payments y captura demorada, determinados pagos autorizados admiten cancelar la orden durante una ventana previa a captura. La documentación indica hasta 15 minutos y exclusiones, incluidos pedidos con pagos combinados y algunos medios/países. Tras la captura se requiere reembolso. No debe trasladarse esa ventana a Mercado Pago o a nuestra implementación.

Fuente: [pagos con tarjeta y captura demorada](https://help.shopify.com/en/manual/sell-in-person/shopify-pos/payment-management/card-payments).

## Propuesta para La Rústica

1. Abrir la venta original y mostrar comprobantes, artículos, cantidades y pagos con sus devoluciones anteriores.
2. Elegir devolución total o parcial, motivo y cantidades/importes. Validar saldo acreditable tanto por artículo como por pago; usar precios/impuestos originales.
3. Presentar por separado el documento fiscal, el reintegro del dinero y el destino de la mercadería, con sus estados individuales. Una NC no debe marcar por sí sola que el dinero ya se devolvió.
4. Proponer los medios originales y permitir distribuir el reintegro dentro del saldo pendiente de cada uno. Registrar efectivo efectivamente entregado; integración electrónica confirmada por proveedor; gestión externa documentada cuando el medio es manual. Cuenta corriente puede requerir reducir deuda o reconocer saldo, según el estado de la operación.
5. Permitir al responsable decidir qué mercadería vuelve a stock; para carne no proponer reposición automática. Mantener trazabilidad individual cuando corresponda.
6. Solicitar permiso de devolución, conservar motivo/actor, evitar duplicación por reintento y recuperar operaciones pendientes sin repetir NC ni reintegro.

Ejemplo propuesto: compra de $20.000, con $8.000 en efectivo y $12.000 por Mercado Pago. Para devolver $10.000 se podría proponer $4.000 en efectivo y $6.000 por Mercado Pago. Es una distribución de ejemplo, no una regla impuesta por los sistemas investigados. Los reintegros acumulados por medio no superarían sus pagos originales. Falta acordar excepciones y orden de ejecución/conciliación entre NC y reintegro antes de implementar.
