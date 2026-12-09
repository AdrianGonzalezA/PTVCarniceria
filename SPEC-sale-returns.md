# Devoluciones de ventas y notas de crédito — RF-18

Autorizado el 07/12/2026: desarrollar y revisar sin abrir Caja 1. Se parte de la comparación Odoo/Shopify y de RF-18. La base sigue siendo únicamente carnicerias_test_visual.

## Circuito

Desde el menú superior, Devoluciones / Notas de crédito abre búsqueda de ventas de la sucursal por cliente, documento o número. Se seleccionan cantidades totales o parciales, motivo y reposición explícita. Se muestran los pagos originales y el saldo reintegrable. Las cantidades e importes ya reservados por devoluciones pendientes también cuentan para impedir duplicación.

Cada devolución conserva venta, comprador, precios e impuestos originales, operador, caja, motivo, líneas y destino del dinero. La NC fiscal, el reintegro y el stock tienen estados separados. La venta original nunca se borra ni se modifica. No se vuelve a abrir una pieza vendida implícitamente.

## Reglas

- Cantidades con precisión de tres decimales; unidades enteras. Límites por renglón, pago y total. Redondeo acumulativo para que sucesivas parciales sumen exactamente el original con descuento e IVA.
- Reposición desmarcada por defecto. No reintegrar stock sin decisión explícita; las piezas trazables exigen devolución íntegra y estado compatible.
- NC A/B en WSFE homologación, vinculada al comprobante autorizado original; conservar intentos y correlativos con bloqueo compartido. Error o timeout conserva el estado pendiente y no habilita un segundo reintegro.
- Dinero: efectivo requiere confirmación de entrega; medios manuales requieren constancia de gestión externa; Mercado Pago conserva referencia/idempotencia y solo se considera devuelto con confirmación del proveedor. No inferir devolución de dinero a partir de la NC.
- Cuenta corriente distingue reducción de deuda de recuperación de saldo a favor; no registra salida de efectivo por un ajuste de deuda.
- Permiso específico de devolución y empresa/sucursal/caja con apertura vigente. Auditoría e idempotencia. Las consultas no modifican datos.

## Entregas y verificación

1. Cálculo y persistencia con límites y redondeos probados.
2. Búsqueda, selección y registro desde el menú; recuperación de devoluciones pendientes.
3. NC homologación y reintegros con movimientos idempotentes; stock y cuenta corriente.
4. Resumen del comprobante, reportes y validación en la base única con fixtures aislados retirados al terminar; no inspeccionar ventanas.

Comandos: dotnet test tests/Carnicerias.ArchitectureTests/Carnicerias.ArchitectureTests.csproj --configuration ReturnsProfile; pruebas puras filtradas de WSFE y retornos; npm test -- --watch=false, npm run lint y npm run build en Carnicerias.Web. Migración aditiva con respaldo previo. No ejecutar suites que creen otras bases, ni abrir Electron hasta nuevo pedido del usuario.

Fuentes: manual WSFEv1 v4.8 (01/12/2026), https://www.arca.gob.ar/fe/ayuda/documentos/wsfev1-RG-4291.pdf ; devoluciones Orders Point/QR, https://www.mercadopago.com.ar/developers/es/docs/mp-point/payment-processing y https://www.mercadopago.com.ar/developers/es/docs/qr-code/payment-processing .

## Estado de primera versión

Implementación disponible para revisión desde el menú. Ver [guía y límites de laboratorio](documentacion/producto/devoluciones-y-notas-de-credito.md). Los pendientes antiguos se recuperan buscando la venta y recorriendo sus devoluciones por páginas. Un reintegro confirmado como failed/canceled conserva evidencia, no contabiliza dinero y no bloquea el cierre; requiere conciliación para continuar. Las piezas completas repuestas pueden venderse nuevamente sin reusar tickets QR ni modificar ventas anteriores. Las correcciones de cobranzas vinculadas a crédito por devolución se bloquean hasta conciliación.

Vista de NC A/B autorizada disponible desde devoluciones, con factura asociada y QR; no vuelve a emitir ni reintegrar. Reposición por producto con clave estable distinta, sin duplicación al finalizar nuevamente.

Pendientes explícitos: prueba externa ARCA/MP, exportación PDF/impresión de NC, envío por correo y conciliación asistida de resultados inciertos. El permiso del cajero de La Rústica se concedió el 09/12/2026 tras la autorización explícita del usuario.
