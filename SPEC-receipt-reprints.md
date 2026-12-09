# Consulta y reimpresión administrativa de comprobantes

Pedido autorizado el 09/12/2026. Acceso desde Administración → Negocio → Comprobantes y reimpresión, con permiso organization.manage y alcance de la empresa actual, incluyendo sucursales de esa empresa. No requiere caja abierta.

## Comportamiento

- Listado paginado sin texto y sugerencias al buscar ventas y NC: tickets internos, tickets fiscales, facturas electrónicas y NC A/B. Filtros por sucursal, fechas argentinas, clase y búsqueda por nombre/CUIT de cliente, número de comprobante, devolución o identificador; coincidencias en desplegable debajo del campo.
- Ver copia tanto en el portal Chrome como en el POS, reimprimir mediante diálogo del navegador o selector del sistema, y descargar una copia PDF. Copias marcadas REIMPRESIÓN y con número, CAE, fecha e importes originales. No se utiliza el comando fiscal de emisión de la Hasar.
- Leer precios, descuentos, impuestos y datos fiscales persistidos; no reconstruir desde precios o impuestos actuales. No emitir comprobantes, mover dinero/stock ni alterar el estado de ventas o devoluciones.
- Comprobantes fiscales sin autorización o datos completos quedan identificados y bloqueados para reimpresión fiscal. No sustituirlos silenciosamente por un ticket interno.
- La NC usa el mismo comprobante guardado que la vista desde devoluciones; el permiso administrativo no exige ser el cajero original ni estar en su caja. Aislamiento por empresa obligatorio.

## Contrato

GET /api/admin/receipts?search=&kind=&from=&to=&branchId=&page=1 devuelve {items,page,pageSize,totalItems}. Items: {id,sourceId,saleId,kind,date,branchId,branchName,customer,document,total,pointOfSale,number,voucherType,canReprint,status}. kind: nonFiscalTicket, fiscalTicket, electronicInvoice, creditNote.
GET /api/admin/receipts/sales/{id}/document y /returns/{id}/document devuelven {sale,fiscal,creditNote?,branch,terminal,cashier}, compatibles con el visor existente. Solo consultas protegidas y sin llamadas a proveedores.

## Entregas y verificación

1. Contrato y representación segura de copia/impresión local con pruebas.
2. Consultas y reconstrucción administrativa desde datos persistidos; pruebas HTTP con empresas temporales retiradas dentro de la base única existente.
3. Pantalla administrativa con estados, filtros y acciones; pruebas de interfaz, lint y compilaciones.
4. Resguardar datos existentes, registrar horas y actualizar el POS cuando el usuario cierre solo su ventana. No controlar ni inspeccionar ventanas. Las pruebas no imprimen en equipos físicos.
