# Inventario funcional del POS Carnicerías

**Revisión del 09/12/2026:** conciliados CAJ-04, VEN-05 y VEN-06 con los cambios del 17/11, sin un ensayo operativo nuevo. El corte original y la evidencia histórica se conservan. Guía para el 11/12: [demo de cliente](demo-cliente-2026-12-11.md).

**Corte:** 16/11/2026 · rama `feature/ui-v2` · código base `9db6f8e`.

**Propósito:** comparar capacidades concretas con otros puntos de venta. Este documento describe el producto implementado, sus límites y lo que falta comprobar; no certifica aptitud productiva.

## Cómo leer el inventario

| Estado | Significado |
| --- | --- |
| **Implementado** | Hay flujo de interfaz, API o lógica correspondiente en el repositorio y evidencia de pruebas automatizadas previas. Puede faltar la aceptación manual del PO. |
| **Laboratorio** | El flujo existe, pero se verificó con homologación, sandbox, puertos virtuales o hardware retirado; requiere validación con el dispositivo/servicio de destino. |
| **Parcial** | Hay una parte usable, pero la capacidad completa indicada tiene un límite funcional conocido. |
| **No disponible** | No se encontró un flujo entregado para esa capacidad; una especificación o una pantalla de configuración no equivale a operación completa. |

El relevamiento contrastó las rutas Angular y los endpoints .NET con el [plan de incrementos](<../../PLan Revsion 112026/PLAN_EJECUCION_AJUSTADO.md>), los [resultados de aceptación técnica I24](../desarrollo/estado-i24-20261106.md) y los cambios posteriores del 11/11. **No se ejecutó un recorrido nuevo de cajas ni pruebas sobre PostgreSQL para redactar este inventario.** La revisión documental del 07/12/2026 corrigió en el manual las diferencias identificadas de usuarios, caja, dispositivos, recepción y transferencias. Se mantiene separado lo implementado de la aceptación operativa pendiente.

## Cambios incorporados en diciembre

| Capacidad | Estado al 09/12 |
|---|---|
| Identidad de empresa | Datos fiscales y comerciales, logo para pantalla e impresión, dentro de Organización |
| Catálogo La Rústica | 120 activos en siete categorías; PLU de cinco dígitos y EAN comerciales; IVA asignado |
| Categoría inicial | Vacuna predeterminada por perfil POS, iconos por categoría |
| Clientes y comprobantes | CUIT primero/foco inicial, búsqueda de ficha fiscal, email/teléfono editables, actualización desde ARCA y alternativa manual |
| Padrón real independiente | Configuración de certificado productivo separada de facturación homologación; certificado/ensayo pendiente |
| Devoluciones y NC | Parciales/totales, reposición optativa, ajuste de cuenta, autorización fiscal y reintegros separados; NC visibles en POS |
| Reimpresión administrativa | Tickets, facturas y NC, visor/copia PDF/impresora del sistema, sin reemitir ni afectar caja/stock |
| Búsquedas y fechas | Sugerencias en el campo, grillas para listados/informes; dd/MM/yyyy y UTC−3 |

El menú superior del POS incluye devoluciones y cobro de cuenta corriente; los accesos amarillos conservan Cierre de caja y retiro. La terminología visible es **Cierre de caja**. La captura de email no incluye todavía entrega automática por correo. Hay dos NC autorizadas de homologación en La Rústica; falta aceptación operativa completa y reintegros reales de sandbox. Ver [backlog vigente](backlog-vigente-2026-12-09.md) y [reimpresión](reimpresion-comprobantes.md).

## 1. Empresas, acceso y permisos

| ID | Funcionalidad desarrollada | Estado y límite |
| --- | --- | --- |
| ACC-01 | Alta de empresas y primer administrador por un SuperAdmin del POS; usuarios homónimos pueden pertenecer a empresas distintas. | Implementado. La administración de una empresa no administra las demás. |
| ACC-02 | Sucursales y varias cajas por sucursal, con activación/inactivación y credencial individual de terminal Electron. | Implementado. La caja muestra empresa, sucursal y nombre antes del ingreso; queda vinculada a su sucursal. |
| ACC-03 | Acceso de cajeros y administradores con contraseña, sesión y contexto de empresa/sucursal; selección de sucursal solo donde la instalación compartida la requiera. | Implementado. En una instalación vinculada a sucursal, la caja no ofrece selector de empresa ni de sucursal. |
| ACC-04 | Usuarios de empresa: alta, edición, activación, asignación a sucursales, cambio de rol, cierre de sesiones y restablecimiento de contraseña. | Implementado. Puede crearse otro administrador de la misma empresa; no se modifica el propio rol desde esa pantalla. |
| ACC-05 | Roles operativos de administrador, cajero y producción, con protección de rutas y permisos verificados también en la API. | Implementado. La pantalla **Funciones por rol** permite configurar por empresa los permisos de recepción y transferencia para administrador/cajero; no es aún un diseñador general de roles o permisos. |
| ACC-06 | Tema visual **Original** o **Nocturno**, guardado por perfil de navegador/Electron. | Implementado. Cambiar el navegador no cambia automáticamente el perfil de una caja Electron. |

**Evidencia:** [rutas y guardas](../../src/Carnicerias.Web/src/app/app.routes.ts), [usuarios y roles](../../src/Carnicerias.Web/src/app/features/users/users-page.html), [API de usuarios](../../src/Carnicerias.Api/Users/UserEndpoints.cs), [permisos configurables](../../src/Carnicerias.Api/Users/CompanyRolePermissionEndpoints.cs), [credenciales de caja](../../src/Carnicerias.Api/Pos/PosTerminalEndpoints.cs), [temas](../../src/Carnicerias.Web/src/app/core/theme/visual-theme.ts).

## 2. Caja y rendición

| ID | Funcionalidad desarrollada | Estado y límite |
| --- | --- | --- |
| CAJ-01 | Apertura de turno identificando al cajero responsable y editando el fondo inicial sugerido a partir del último cierre de la misma caja física. | Implementado. La pantalla de apertura muestra solo **Monto que queda en caja**; la referencia al cierre anterior se usa para el sugerido. |
| CAJ-02 | Varias cajas y turnos simultáneos en una sucursal, separados por terminal y responsable. | Implementado. Sin turno abierto no se puede operar el POS. |
| CAJ-03 | Resumen del turno abierto con ventas, cobros por medio, cargos a cuenta, pagos aprobados pendientes y efectivo contable; retiros separados. | Implementado. El efectivo contable no sustituye el dinero contado físicamente. |
| CAJ-04 | Retiro de efectivo con disponible visible, motivo y autorización presencial de un responsable con PIN desde el POS. | Implementado. Excluye efectivo de ventas pendientes del disponible y actualiza el saldo tras aprobar. Las solicitudes antiguas pendientes siguen bloqueando el cierre y se resuelven administrativamente. |
| CAJ-05 | Cierre bloqueado si hay tickets o ventas con pagos pendientes; ingreso de efectivo contado y entregado, diferencia y rendición final. | Implementado. El relevo exige que el nuevo cajero ingrese con su usuario y abra otro turno. |
| CAJ-06 | Impresión o PDF del resumen **antes** de confirmar el cierre, marcado provisional, y del informe definitivo luego de cerrarlo. | Implementado. La descarga o impresión provisional no cierra la caja; una falla de impresión no revierte el cierre. |
| CAJ-07 | Consulta histórica y reimpresión/descarga del informe de cierre. | Implementado. Los cierres antiguos sin snapshot completo se leen con compatibilidad limitada a los datos disponibles. |

**Evidencia:** [pantalla POS](../../src/Carnicerias.Web/src/app/features/pos/pos-page.html), [API de turnos](../../src/Carnicerias.Api/Inventory/CashierShiftEndpoints.cs), [API de retiros](../../src/Carnicerias.Api/Inventory/CashWithdrawalEndpoints.cs), [informe](../../src/Carnicerias.Infrastructure/ShiftClosingReport.cs), [pruebas del informe Electron](../../src/Carnicerias.Pos/tests/shift-closing-report.test.ts).

## 3. Armado de ventas en el POS

| ID | Funcionalidad desarrollada | Estado y límite |
| --- | --- | --- |
| VEN-01 | Catálogo por categorías con búsqueda por nombre, código principal y códigos alternativos de venta activos; entrada por teclado o lector de barras. | Implementado. Los códigos de bulto de compra se excluyen de la venta. |
| VEN-02 | Lista de precios habilitada por sucursal, elegida por el cajero para el ticket. | Implementado. Queda fija cuando hay renglones; el costo del artículo no determina el precio de venta. |
| VEN-03 | Actualización automática de categorías y precios en cajas abiertas. | Implementado con pruebas automatizadas. Los renglones ya agregados conservan el precio capturado; la revisión simultánea en dos Electron sigue pendiente. |
| VEN-04 | Refresco de existencias y listas al operar, recuperar conexión o enfocar la caja; reintento ante fallas. | Implementado. Si no se puede verificar stock/lista, el ticket existente se conserva y se bloquea agregar o cobrar hasta recuperar consistencia. |
| VEN-05 | Venta por kilos con hasta tres decimales o por unidades enteras. | Implementado. Se retiró el campo de piezas físicas opcional; una pieza trazable conserva su conteo interno. Modalidad y unidad se definen en el artículo. |
| VEN-06 | Lectura automática y continua de balanza asignada al abrir un artículo pesable; ingreso manual sin balanza y excepción con PIN/motivo ante falla. | Laboratorio. El simulador genera peso y QR de 3 a 6 cortes distintos; Leer QR carga renglones separados por PLU. El protocolo físico del modelo del cliente y la lectura de Caja B siguen pendientes de verificar. |
| VEN-07 | Código de pieza trazable: resuelve artículo y kilos de la etiqueta recibida; cada pieza conserva un renglón individual con identificador. | Implementado. El peso de la pieza no se edita en el ticket y escanearla no crea stock. |
| VEN-08 | Control de disponibilidad antes de agregar y al guardar; venta genérica sin stock únicamente cuando el artículo la tiene habilitada. | Implementado. Las piezas trazables mantienen exigencia estricta de disponibilidad. |
| VEN-09 | Reserva exclusiva de pieza en borradores de venta y órdenes de producción, con recuperación; el despacho de transferencia exige que la pieza siga disponible. | Implementado técnicamente. Concurrencia PostgreSQL y HTTP probada; operación de dos cajas Electron y corte real pendientes. El borrador de transferencia no reserva la pieza. |
| VEN-10 | Cuatro tickets A–D independientes por caja/cajero/turno, guardados en PostgreSQL y recuperables tras reiniciar Electron. | Implementado. Una edición que todavía no se guardó no se promete recuperable. |
| VEN-11 | Edición y eliminación de renglones comunes, cancelación del borrador y liberación de sus reservas. | Implementado. Una venta confirmada no se anula mediante **Cancelar venta**. |
| VEN-12 | Descuento fijo en pesos sobre el ticket, con motivo y permiso del cajero. | Implementado. La columna de descuento por renglón se muestra en cero; no hay promoción ni descuento individual configurado por producto. |
| VEN-13 | Ingreso decimal localizado: `,` o `.` como separador decimal al escribir, visualización argentina con miles `.` y decimales `,`; selección contextual de campos numéricos y retorno del foco al lector. | Implementado con pruebas de interfaz; recorrido operativo en Electron pendiente. |

**Evidencia:** [POS Angular](../../src/Carnicerias.Web/src/app/features/pos/pos-page.ts), [plantilla del ticket](../../src/Carnicerias.Web/src/app/features/pos/pos-page.html), [borradores](../../src/Carnicerias.Api/Sales/SaleDraftEndpoints.cs), [confirmación](../../src/Carnicerias.Api/Sales/SaleConfirmationEndpoints.cs), [reserva de piezas](../../src/Carnicerias.Api/Inventory/PieceReservationTransactions.cs), [pruebas POS](../../src/Carnicerias.Web/src/app/features/pos/pos-page.spec.ts).

## 4. Cierre de venta y medios de pago

| ID | Funcionalidad desarrollada | Estado y límite |
| --- | --- | --- |
| COB-01 | Cierre guiado en tres pasos: **Cliente → Comprobante → Cobro**, con retroceso antes de registrar pagos y recuperación del cobro iniciado. | Implementado. El tipo de cliente y de comprobante se eligen al cerrar, no en el catálogo de venta. |
| COB-02 | Consumidor final u otro cliente con CUIT, ficha fiscal local y consulta de padrón ARCA homologación; carga manual si la respuesta no permite determinar datos. | Laboratorio. La respuesta del padrón de homologación puede diferir de producción; no se inventa condición de IVA. |
| COB-03 | Plan de cobro con varios medios y varias operaciones del mismo medio, cada una con identificador, importe, referencia y estado. | Implementado. Los pagos parciales aprobados quedan registrados y recuperables; la venta solo termina cuando el cobro se completa y confirma. |
| COB-04 | Efectivo con importe recibido y vuelto. | Implementado. Es el único medio que admite ingreso superior al saldo a cubrir. |
| COB-05 | Débito y crédito manuales con marca/procesador, terminal, lote, cupón y autorización. | Implementado como registro declarado por el cajero; no hay autorización bancaria integrada. No se guarda PAN/CVV. |
| COB-06 | Transferencia manual con entidad de origen, fecha y referencia. | Implementado como registro declarado; no hay verificación bancaria automática. |
| COB-07 | Cheque manual con banco, sucursal, número, titular, CUIT, emisión y fecha de cobro. | Parcial. Se registra en la venta, pero no existe cartera, depósito, rechazo ni ECHEQ. |
| COB-08 | Mercado Pago por caja: QR dinámico, QR fijo del puesto o terminal Point, con importe de la venta y selección del modo disponible. | Laboratorio/sandbox. Solo se considera cobrado tras acreditar y verificar la orden; el cajero confirma después la venta. |
| COB-09 | Consulta automática periódica y consulta manual de órdenes Mercado Pago, cancelación cuando procede, recuperación e idempotencia ante timeout/reintento. | Implementado; el endpoint de webhook firmado existe, pero necesita URL HTTPS pública y secreto configurados. No hay conciliador de fondo continuo para todas las órdenes. |
| COB-10 | Confirmación de venta idempotente que verifica cobros y actualiza venta, libro de caja y stock sin repetirlos ante reintentos. | Implementado con pruebas técnicas HTTP. Queda pendiente el recorrido operativo completo con dos cajas y pasarela real de sandbox. |

**Evidencia:** [wizard POS](../../src/Carnicerias.Web/src/app/features/pos/pos-page.html), [plan de cobro](../../src/Carnicerias.Api/Sales/SaleCheckoutEndpoints.cs), [confirmación](../../src/Carnicerias.Api/Sales/SaleConfirmationEndpoints.cs), [Mercado Pago](../../src/Carnicerias.Api/Payments/MercadoPagoPaymentEndpoints.cs), [webhook](../../src/Carnicerias.Api/Payments/MercadoPagoWebhookEndpoints.cs), [detalle de instrumentos y padrón](../despliegue/cobro-instrumentos-y-padron-20261111.md).

## 5. Cuenta corriente y clientes

| ID | Funcionalidad desarrollada | Estado y límite |
| --- | --- | --- |
| CTA-01 | ABM de clientes con código, datos de contacto/fiscales, estado activo y habilitación explícita de cuenta corriente. | Implementado. Tener ficha fiscal no habilita crédito automáticamente. |
| CTA-02 | Cargar total o parte de una venta a cuenta corriente, combinado con otros medios si corresponde; aplicar saldo a favor parcial o total. | Implementado. La carga a cuenta no ingresa dinero en caja; usar saldo a favor no lo ingresa otra vez. |
| CTA-03 | Cobro parcial o total de deuda desde el POS con varios medios, efectivo con vuelto y recibo interno no fiscal. | Implementado. Puede utilizar Mercado Pago si la caja está configurada y la orden se acredita. |
| CTA-04 | Imputación automática a ventas más antiguas o asignación manual de importes; excedente como saldo a favor. | Implementado. Las operaciones mantienen su identificación para reintentos. |
| CTA-05 | Estado de cuenta con deuda por venta, cobranzas, anticipos/saldo a favor y recibos. | Implementado. El panel de negocio agrega también deuda y crédito de la empresa presente en esa instalación. |
| CTA-06 | Corrección auditada de cobro interno: reasignar a otro cliente o revertir caja con motivo. | Implementado. No ejecuta reintegros bancarios; con Mercado Pago, la reversión de caja se bloquea hasta tener devolución integrada. |
| CTA-07 | Recuperación local de una cobranza Mercado Pago incierta y opción **Dejar pendiente y seguir** para atender otro cliente. | Parcial. La bandeja depende del perfil Electron/turno; falta conciliación persistida entre turnos y equipos. |

**Evidencia:** [clientes](../../src/Carnicerias.Api/Customers/AdminCustomerEndpoints.cs), [cobranza](../../src/Carnicerias.Api/Customers/CustomerCollectionEndpoints.cs), [correcciones](../../src/Carnicerias.Api/Customers/CustomerCollectionCorrectionEndpoints.cs), [estado de cuenta](../../src/Carnicerias.Web/src/app/features/admin/accounts-page.ts), [cobro POS](../../src/Carnicerias.Web/src/app/features/pos/account-collection-dialog.ts).

## 6. Comprobantes, impuestos y ARCA

| ID | Funcionalidad desarrollada | Estado y límite |
| --- | --- | --- |
| FIS-01 | Selección por venta de ticket no fiscal, ticket fiscal o factura electrónica; datos fiscales del receptor guardados como snapshot de la venta. | Implementado. La salida fiscal de esta instalación es de prueba. |
| FIS-02 | Catálogo de IVA y otros gravámenes por empresa; asignación a uno, varios o todos los artículos existentes, retiro de IVA vigente e historial de reglas. | Parcial. IVA se usa en la venta/factura; otros gravámenes pueden configurarse pero no se calculan ni cobran. |
| FIS-03 | Factura A con neto e IVA discriminado; factura B con precio final que incluye IVA y desglose informativo; redondeo consistente por renglón. | Implementado. El impuesto de una venta confirmada no se recalcula si luego cambia el catálogo. |
| FIS-04 | Configuración administrativa de emisor, punto de venta y PFX con vencimiento; autenticación WSAA y solicitud/consulta de CAE por WSFE. | Laboratorio de ARCA homologación. No está habilitada emisión fiscal productiva. |
| FIS-05 | Conciliación de intentos de emisión y numeración fiscal compartida, con bloqueo por emisor/punto/tipo, consulta del último autorizado y reintento de venta ya confirmada. | Implementado técnicamente; queda por comprobar el reintento fiscal real en Electron después del arreglo del 11/11. |
| FIS-06 | PDF descargable de comprobante y QR de factura; salida térmica de factura autorizada y ticket fiscal según impresora asignada. | Laboratorio. Un error al descargar/imprimir no duplica venta, cobro ni stock. |
| FIS-07 | Libro IVA Ventas con comprobantes que tienen CAE, filtros y exportación Excel; históricos fiscalmente incompletos separados. | Implementado técnicamente. Falta contrastar un nuevo comprobante emitido con ARCA contra el libro. |

**Evidencia:** [catálogo fiscal](../../src/Carnicerias.Api/Catalog/AdminTaxCatalogEndpoints.cs), [asignación de IVA](../../src/Carnicerias.Api/Catalog/AdminProductTaxEndpoints.cs), [emisión ARCA](../../src/Carnicerias.Api/Fiscal/FiscalDocumentEndpoints.cs), [libro IVA](../../src/Carnicerias.Api/Fiscal/FiscalSalesBookEndpoints.cs), [PDF Electron](../../src/Carnicerias.Pos/src/receipt-pdf.ts), [corrección de numeración](../desarrollo/fix-numeracion-arca-20261111.md).

## 7. Catálogos, precios e importación administrativa

| ID | Funcionalidad desarrollada | Estado y límite |
| --- | --- | --- |
| CAT-01 | ABM de categorías con nombre, activación y desactivación. | Implementado. Los cambios llegan a las cajas abiertas por el refresco de catálogo; la pantalla administrativa no configura el icono ni un orden manual. |
| CAT-02 | ABM de artículos: código principal, denominación, categoría, modalidad peso/unidad, unidad, costo estadístico opcional, política de venta genérica sin stock y agrupador anatómico opcional. | Implementado. El costo no se usa para calcular el precio de venta. |
| CAT-03 | Códigos alternativos de venta separados de códigos de bulto para compra, con factor de unidades por bulto. | Implementado. La conversión de bultos ocurre exclusivamente durante recepción, nunca durante venta. |
| CAT-04 | Listas de precios y precios por artículo con habilitación por sucursal, vigencias e historial. | Implementado. Cambiar un precio no revaloriza renglones existentes. |
| CAT-05 | Plantillas `.xlsx`, ejemplos, previsualización y confirmación para categorías, artículos/códigos, listas/precios y clientes. | Implementado. Un artículo principal existente se informa como **No importado**; pueden añadirse códigos alternativos nuevos. |
| CAT-06 | Catálogo de proveedores para documentos de recepción. | Implementado. No existe aún integración automática con ERP del frigorífico/abastecedor. |
| CAT-07 | Tipos de producción configurables para clasificar órdenes. | Implementado. La configuración no infiere genealogía física pieza a pieza. |

**Evidencia:** [categorías](../../src/Carnicerias.Api/Catalog/AdminCategoryEndpoints.cs), [artículos](../../src/Carnicerias.Api/Catalog/AdminProductEndpoints.cs), [códigos](../../src/Carnicerias.Api/Catalog/AdminProductCodeEndpoints.cs), [listas](../../src/Carnicerias.Api/Catalog/AdminPriceListEndpoints.cs), [Excel](../../src/Carnicerias.Api/Imports/AdminExcelImportEndpoints.cs), [proveedores](../../src/Carnicerias.Api/Inventory/AdminSupplierEndpoints.cs).

## 8. Existencias, piezas y movimientos

| ID | Funcionalidad desarrollada | Estado y límite |
| --- | --- | --- |
| INV-01 | Saldo físico por artículo y sucursal, cantidad reservada, saldo protegido por pieza trazable, cuarentena histórica y disponible. | Implementado. La sucursal es la única ubicación de stock modelada; no hay depósitos internos. |
| INV-02 | Ajuste manual de existencias desde modal, suma o resta, descripción opcional y movimiento auditable. | Implementado. No puede quitar stock comprometido por reservas/piezas protegidas. |
| INV-03 | Importación Excel de variaciones de stock por artículo con plantilla, vista previa y aplicación completa o rechazo. | Implementado. No crea piezas trazables ni reemplaza el saldo: suma/resta la variación. |
| INV-04 | Recepción documentada por proveedor: borrador, renglones genéricos, cantidades efectivas, diferencia, aprobación única y cancelación. | Implementado técnicamente. Lecturas físicas e interfaz requieren validación operativa. |
| INV-05 | Recepción de varias piezas trazables identificadas por etiqueta, peso y origen; perfil de código parametrizable y versionado. | Implementado. Existe carga manual y lectura en recepción; no hay importador masivo de piezas desde ERP. |
| INV-06 | Códigos de bulto xN en recepción y Excel, con factor capturado en el documento e incorporación de unidades reales al stock. | Implementado técnicamente. Una edición posterior del factor no altera la recepción histórica. |
| INV-07 | Estados de piezas disponibles, reservadas, vendidas, transferidas y consumidas; auditoría de transiciones y liberación excepcional por administrador con motivo. | Implementado técnicamente. Una pieza vendida sólo vuelve a estar disponible tras una devolución completa finalizada con reposición. |
| INV-08 | Piezas históricas ambiguas en `HistoricalUnverified`, kilos inmovilizados y conciliación administrativa con evidencia; estado final `ReconciledUnavailable` cuando corresponde. | Implementado técnicamente. No se inventan vínculos con ventas históricas. |
| INV-09 | Transferencia saliente con borrador, renglones, despacho, egreso de stock y remito exportable. | Implementado técnicamente. El destino no necesita tener instalado el POS. |
| INV-10 | Recepción de transferencia por remito manual o JSON: cantidad enviada/recibida, acreditación solo de lo recibido, diferencias y pieza de origen verificable si hay despacho local. | Implementado técnicamente. El JSON exportado no tiene firma criptográfica; un origen externo queda declarado, no autenticado. |
| INV-11 | Kardex por artículo/sucursal con fecha, tipo, documento conocido, filtros, paginación, saldo progresivo y resumen conciliable. | Implementado técnicamente. No se inventa documento para movimientos históricos sin vínculo. |
| INV-12 | Conteo físico con borrador, medición, revisión y aprobación/rechazo administrativa; detección de conteo obsoleto. | Implementado técnicamente. Los ajustes manuales y Excel conservan su flujo propio sin esa aprobación. |
| INV-13 | Política de **solo medición de masa** para artículos por peso, con agrupador anatómico opcional y snapshot en cada línea de conteo. | Implementado técnicamente. No calcula rendimiento teórico ni stock anatómico por corte. |

**Evidencia:** [existencias](../../src/Carnicerias.Api/Inventory/InventoryEndpoints.cs), [recepciones](../../src/Carnicerias.Api/Inventory/InventoryReceiptEndpoints.cs), [piezas](../../src/Carnicerias.Api/Inventory/InventoryPieceEndpoints.cs), [transferencias](../../src/Carnicerias.Api/Inventory/InventoryTransferEndpoints.cs), [recepción destino](../../src/Carnicerias.Api/Inventory/InventoryTransferReceiptEndpoints.cs), [conteos](../../src/Carnicerias.Api/Inventory/PhysicalStockCountEndpoints.cs), [kardex](../../src/Carnicerias.Api/History/AdminHistoryEndpoints.cs).

## 9. Producción

| ID | Funcionalidad desarrollada | Estado y límite |
| --- | --- | --- |
| PRO-01 | Módulo protegido por permiso, tipos configurables y órdenes abiertas con varios insumos y salidas por peso/unidad. | Implementado técnicamente; revisión visual de punta a punta pendiente. |
| PRO-02 | Reserva exclusiva de piezas trazables de entrada mientras la orden permanece abierta; liberación al quitar línea o cancelar. | Implementado técnicamente; concurrencia HTTP probada. |
| PRO-03 | Cierre transaccional e idempotente: consume insumos, acredita salidas, registra piezas nuevas, merma y balance de masa. | Implementado técnicamente. No hay genealogía exacta 1:1 entre pieza de entrada y salida. |
| PRO-04 | Etiquetas Code128 de salida y corrección por nueva orden vinculada sin editar la cerrada. | Laboratorio. La generación se probó; falta impresión física de etiquetas y recorrido con usuarios. |

**Evidencia:** [pantalla de producción](../../src/Carnicerias.Web/src/app/features/production/production-page.ts), [API de órdenes](../../src/Carnicerias.Api/Production/ProductionOrderEndpoints.cs), [cierre](../../src/Carnicerias.Api/Production/ProductionOrderCloseEndpoints.cs), [resultado técnico](../historico/desarrollo/resultado-i22-i23-20261106.md).

## 10. Administración, reportes y central

| ID | Funcionalidad desarrollada | Estado y límite |
| --- | --- | --- |
| ADM-01 | Administración web separada en **Negocio** y **Configuración**, con grillas y edición/detalle en modales según módulo. | Implementado. El administrador puede usar navegador; el POS de caja se revisa en Electron. |
| ADM-02 | Tablero local de hoy: ventas, cobros, cargos a cuenta, cobranzas/devoluciones, turnos abiertos y efectivo contable, con filtro de sucursal. | Implementado. Es un panel comercial, no facturación fiscal. |
| ADM-03 | Historial de ventas con filtros por sucursal, caja, fecha y tipo de comprobante, paginación y detalle. | Implementado. Las consultas no modifican ventas. |
| ADM-04 | Historial de turnos, caja/pagos y movimientos de stock, con detalle e informes de cierre. | Implementado. El kardex amplía los filtros del historial de stock. |
| ADM-05 | Portal central con identidad de administradores propia de cada empresa, listado de sucursales y tablero de ventas/pagos por período. | Implementado como **consulta federada en vivo**. Si falta una sucursal, informa datos incompletos y evita un total general engañoso. |
| ADM-06 | Conexiones de sucursales a la central: paquete generado en la sucursal, alta/verificación/rotación/desactivación desde central y credencial protegida. | Implementado. La central consulta identidad y resumen de lectura; no administra ventas/stock de la sucursal. |
| ADM-07 | SuperAdmin **del portal central** para crear empresas centrales y sus administradores, separado del SuperAdmin del POS. | Implementado. La empresa central nueva necesita vincular sus sucursales. |

**Evidencia:** [navegación administrativa](../../src/Carnicerias.Web/src/app/features/admin/admin-page.html), [historial](../../src/Carnicerias.Web/src/app/features/admin/history-page.ts), [API de reportes](../../src/Carnicerias.Api/History/AdminHistoryEndpoints.cs), [portal central](../../src/Carnicerias.Central.Web/src/app/app.html), [consulta central](../../src/Carnicerias.Central.Api/CentralBusinessSummaryEndpoints.cs), [conexiones](../../src/Carnicerias.Central.Api/CentralBranchConnectionEndpoints.cs).

## 11. Dispositivos, impresión y despliegue

| ID | Funcionalidad desarrollada | Estado y límite |
| --- | --- | --- |
| DIS-01 | Caja Electron con credencial y perfil local, interfaz Angular y acceso a dispositivos mediante proceso principal/IPC. | Implementado. Cada perfil corresponde a una caja; no se comparten sus credenciales. |
| DIS-02 | Catálogo de dispositivos por sucursal y asignación por caja de balanza e impresora, incluido **Sin dispositivo**. | Implementado. Puerto COM, velocidad, controlador y papel ESC/POS se configuran en Administración. Un protocolo no soportado requiere controlador nuevo. |
| DIS-03 | Lectura de balanza serial estable y reciente; peso manual si no hay balanza asignada. | Laboratorio de puertos seriales. La caja no intenta leer un dispositivo no asignado. |
| DIS-04 | Impresora de texto serial y comandera ESC/POS de 58/80 mm para tickets/facturas admitidos; PDF descargable aun sin impresora. | Laboratorio. La caja sin impresora asignada no intenta imprimir. |
| DIS-05 | Hasar SMH/P-441F de laboratorio por COM para ticket no fiscal y ticket fiscal B de consumidor final después de CAE. | Laboratorio. Dispositivo discontinuado; falta aceptar el cierre completo con hardware físico. No se envía factura electrónica a esa controladora. |
| DIS-06 | Scripts y guía de laboratorio por sucursal para API, administración, central y varias cajas; respaldo y migraciones versionadas. | Implementado para desarrollo/workshop. No hay instaladores finales de servidor/caja ni despliegue productivo certificado. |

**Evidencia:** [dispositivos de caja](../../src/Carnicerias.Api/Organization/AdminBranchDeviceEndpoints.cs), [Electron](../../src/Carnicerias.Pos/src/main.ts), [balanza](../../src/Carnicerias.Pos/src/serial-scale.ts), [ESC/POS](../../src/Carnicerias.Pos/src/escpos-receipt.ts), [Hasar](../../src/Carnicerias.Pos/src/hasar-sale.ts), [guía de instalación](../despliegue/guia-workshop-por-sucursal.md).

## 12. Seguridad operativa

| ID | Funcionalidad desarrollada | Estado y límite |
| --- | --- | --- |
| SEG-01 | API con contexto de empresa/sucursal, permiso y credencial de caja verificados en servidor para operaciones sensibles. | Implementado. La visibilidad de un botón Angular no sustituye el control de acceso de la API. |
| SEG-02 | Contraseñas con Argon2id, sesiones revocables, cookie de sesión `SameSite=Strict` y límite de intentos de ingreso. | Implementado. Las credenciales de desarrollo no representan una política de contraseñas productiva. |
| SEG-03 | Secretos de pasarelas y certificados resguardados en servidor; el POS recibe disponibilidad y datos operativos acotados, no tokens privados. | Implementado en las integraciones presentes. El despliegue debe conservar también las claves de protección, fuera de Git. |
| SEG-04 | Identificación de actor/operación y motivos en retiros, correcciones de cobro, movimientos y transiciones de piezas. | Implementado en esos flujos. No se afirma una consola universal de auditoría para toda la aplicación. |

**Evidencia:** [autorización operativa](../../src/Carnicerias.Api/Security/OperationalAuthorizationFilter.cs), [sesiones](../../src/Carnicerias.Api/Sessions/SessionEndpoints.cs), [hash de contraseñas](../../src/Carnicerias.Infrastructure/Argon2idPasswordHasher.cs), [configuración de API](../../src/Carnicerias.Api/Program.cs), [configuración Mercado Pago](../../src/Carnicerias.Api/Payments/AdminMercadoPagoSettingsEndpoints.cs).

## Capacidades que no conviene marcar como disponibles ante un competidor

| ID | Capacidad | Estado actual preciso |
| --- | --- | --- |
| LIM-01 | Alojamiento central en nube con sincronización duradera y operación desconectada de Internet. | **No disponible.** El despliegue diseñado es autónomo por sucursal; la central hace consultas en vivo, sin réplica persistida ni cola de sincronización. La sucursal puede operar sin Internet si conserva su servidor y LAN locales, salvo servicios externos. |
| LIM-02 | Caja autónoma ante caída del servidor o LAN de la sucursal. | **No disponible.** Electron necesita su API local para guardar/confirmar operaciones. |
| LIM-03 | Cobro Clover desde un postnet. | **No disponible en el POS.** Sí existen OAuth sandbox, prueba de comercio y consulta de dispositivos; falta dispositivo/flujo de pago integrado y aceptación con Dev Kit. |
| LIM-04 | Devoluciones, notas de crédito y reintegros. | **Primera versión implementada el 07/12/2026.** Cantidades parciales, reposición explícita, reintegro manual o integrado MP, ajuste de cuenta y NC WSFE homologación. NC disponible en visor y reimpresión administrativa/PDF. Pendiente aceptación operativa, reintegros reales de sandbox y conciliación asistida de resultados inciertos. Liquidación bancaria fuera de alcance. Ver [guía](devoluciones-y-notas-de-credito.md). |
| LIM-05 | Cartera y ciclo de vida de cheques, depósito, rechazo, ECHEQ. | **No disponible.** Solo se registra el cheque declarado como medio de cobro. |
| LIM-06 | Importación masiva de piezas de ciclo 2 o enlace automático con ERP frigorífico/abastecedor. | **No disponible.** Existen perfiles de etiqueta, lectura individual y documentos de recepción. |
| LIM-07 | Otros gravámenes calculados/cobrados y fiscalidad productiva ARCA. | **No disponible.** Los gravámenes no IVA son configurables; la emisión ARCA actual se limita a homologación. |
| LIM-08 | Promociones automáticas, fidelización, límites de crédito globales y descuentos por artículo. | **No disponibles.** Existe descuento fijo de ticket y cuenta corriente habilitada por cliente. |
| LIM-09 | Depósitos internos, genealogía exacta entre piezas producidas o balance anatómico teórico por período. | **No disponibles.** El stock se ubica por sucursal y la producción conserva orden, entradas, salidas y masa. |
| LIM-10 | Conciliación de órdenes Mercado Pago pendiente en un servicio central continuo y entre equipos/turnos. | **Parcial.** Hay consulta POS, webhook implementado y recuperación local de cobranzas, pero falta el proceso global continuo y su despliegue público. |
| LIM-11 | Aceptación operativa integral del producto en dos cajas y periféricos reales. | **Pendiente.** El piloto I24 conserva pruebas técnicas, pero el recorrido manual de dos Electron, cortes reales, ARCA, sandbox y hardware aún debe cerrarse. |

## Hoja breve para comparar con cada competidor

Completar **Competidor** con `Sí / Parcial / No / No verificable` y anotar evidencia comercial o de prueba. Los ID de arriba permiten comparar una capacidad concreta sin confundir «configurable» con «operativa».

| Eje | Nuestro corte actual | Competidor | Diferencia observada / evidencia |
| --- | --- | --- | --- |
| Venta por peso, unidad y pieza individual trazable | VEN-05 a VEN-09 |  |  |
| Cuatro tickets y recuperación de venta | VEN-10, COB-03, COB-10 |  |  |
| Caja, turnos, retiros y rendición | CAJ-01 a CAJ-07 |  |  |
| Medios mixtos y pasarelas verificadas | COB-03 a COB-10, LIM-03 |  |  |
| Cuenta corriente y saldo a favor | CTA-01 a CTA-07 |  |  |
| Fiscalidad y comprobantes | FIS-01 a FIS-07, LIM-07 |  |  |
| Recepción, bultos, transferencias y conteos | INV-01 a INV-13 |  |  |
| Producción y etiquetas | PRO-01 a PRO-04 |  |  |
| Excel, catálogo y precios por sucursal | CAT-01 a CAT-07 |  |  |
| Empresa, roles y administración central | ACC-01 a ACC-06, ADM-01 a ADM-07 |  |  |
| Seguridad y segregación de datos | SEG-01 a SEG-04 |  |  |
| Nube y continuidad sin Internet | LIM-01, LIM-02 |  |  |

## Criterio de actualización

Revisar este inventario después de cada incremento que cambie el alcance comercial. Cuando un flujo pase de laboratorio a validado, registrar **qué caja/sucursal, servicio o dispositivo se probó, fecha y resultado**; no sustituir una prueba faltante por la presencia de una opción en pantalla. El [piloto I24](../desarrollo/estado-i24-20261106.md) es la lista vigente de aceptación operativa pendiente.
