# H0 — Diagnóstico de implementación actual

Fecha de auditoría: 02/11/2026. Rama inspeccionada: feature/ui-v2. Alcance: lectura de los nueve Markdown de este directorio, inspección del código y pruebas puras. Las rutas citadas son relativas a la raíz del repositorio. No se consultó ni modificó la base de datos, no se migró y no se hizo una venta de prueba. El estado de una instalación en ejecución y sus dispositivos físicos queda sin verificar.

## Arquitectura observada

| Capa | Implementación comprobada | Evidencia |
| --- | --- | --- |
| POS y administración de sucursal | Angular 22, una aplicación con rutas /pos, /admin y /admin/configuracion, componentes diferidos y guards por permiso. La misma aplicación puede servirse en navegador para administración. | src/Carnicerias.Web/src/app/app.routes.ts:9-33; src/Carnicerias.Web/src/app/app.config.ts:8-15; src/Carnicerias.Web/package.json |
| Terminal de caja | Electron 44 con perfiles separados por caja, puente IPC limitado a dispositivos, PDF e impresión. Configuración y credencial de terminal por perfil. | src/Carnicerias.Pos/src/main.ts:61-89,91-165,214-242; src/Carnicerias.Pos/src/preload.ts; src/Carnicerias.Pos/src/pos-profile.ts; src/Carnicerias.Pos/package.json |
| API de sucursal | ASP.NET Core 10 Minimal API; endpoints agrupados por sesiones, catálogo, ventas, fiscal, cobros, stock, importación, historial, organización y enlace con central. | src/Carnicerias.Api/Program.cs:25-171 |
| Dominio y persistencia | Reglas de venta/impuestos/pagos en Carnicerias.Domain; entidades y DbContext EF Core/Npgsql en Carnicerias.Infrastructure; identidad y permisos en Carnicerias.PlatformAccess. | src/Carnicerias.Domain/Sales/SaleAmountCalculator.cs; src/Carnicerias.Domain/Sales/PaymentSettlement.cs; src/Carnicerias.Infrastructure/PlatformAccessDbContext.cs:9-95; src/Carnicerias.PlatformAccess/PlatformPermissionCatalog.cs |
| Portal central | API y web Angular propios. La central mantiene administradores, instalaciones y credenciales; consulta resúmenes de sucursales mediante conexión autenticada. Su DbContext usa el esquema central_access. El laboratorio local configura la misma base permitida; la topología futura no se decide en H0. | src/Carnicerias.Central.Api/Program.cs:8-105; src/Carnicerias.Central.Infrastructure/CentralAccessDbContext.cs:5-18; src/Carnicerias.Central.Web/src/app/app.html:1-53; tools/Start-RusticaManagedLab.ps1:165 |

La API POS exige una cadena explícita ConnectionStrings:PlatformAccess o CARNICERIAS_CONNECTION_STRING y usa Npgsql (src/Carnicerias.Api/Program.cs:29-38). El arranque local apunta a carnicerias_test_visual en Docker, puerto 55433 (tools/Start-LocalPosApi.ps1:10,52-62). Son configuración y código observados; no se certificó el estado actual del contenedor.

## Pantallas y rutas existentes

| Área | Pantalla o función real | Ruta / componente |
| --- | --- | --- |
| Acceso | Inicio de sesión y contexto operativo; superadmin de empresas | /, /superadmin; src/Carnicerias.Web/src/app/features/welcome/welcome-page.ts; features/manufacturer/manufacturer-page.ts |
| POS | Catálogo, categorías, búsqueda/lector, ticket A/B/C/D, peso/unidad, cobro, cuenta corriente, turno y consulta/ajuste de stock autorizado | /pos; src/Carnicerias.Web/src/app/features/pos/pos-page.ts y pos-page.html; account-collection-dialog.ts |
| Negocio | Panel/resumen, existencias y ajuste modal, recepción de piezas, historial de ventas/turnos/caja/stock, estados de cuenta | /admin, /admin/stock, /admin/pieces, /admin/history, /admin/accounts; src/Carnicerias.Web/src/app/app.routes.ts:12,24-29 |
| Configuración | Artículos/códigos alternativos, categorías, listas/precios, impuestos, clientes, organización/cajas/dispositivos, ARCA, pasarelas, fórmulas de etiquetas, usuarios y vínculo central | /admin/configuracion, /admin/products, /admin/categories, /admin/price-lists, /admin/taxes, /admin/customers, /admin/organization, /admin/arca, /admin/payment-gateways, /admin/barcode-layouts, /users, /admin/central-connection; src/Carnicerias.Web/src/app/app.routes.ts:11-27 |
| Central | Acceso de superadmin central, acceso de administrador central, conexiones a sucursales y dashboard | src/Carnicerias.Central.Web/src/app/app.html:1-53 y componentes central-manufacturer-page.ts, central-branch-connections.ts, central-business-dashboard.ts |

El menú de negocio ya enlaza /admin/stock y /admin/pieces; configuración enlaza maestros y pasarelas (src/Carnicerias.Web/src/app/features/admin/admin-page.html:118-138). No se observó en rutas ni menús una pantalla de Libro IVA, compras/remitos, inventario físico o producción. Esta constatación se cruzó con endpoints y entidades en la matriz; no se dedujo solo de nombres de archivos. No se inspeccionó visualmente una caja en esta petición; cualquier revisión visual posterior del POS debe hacerse en Electron.

## Circuitos operativos que deben preservarse

- La apertura/cierre de turno exige usuario, sucursal y terminal; el cierre rechaza borradores y usa transacción serializable. La respuesta suma caja desde cash_ledger y ventas/cuenta corriente por turno: src/Carnicerias.Api/Inventory/CashierShiftEndpoints.cs:14-19,27-49,86-135,146-205.
- Los cuatro borradores A/B/C/D están persistidos por caja/turno y su precio queda congelado: src/Carnicerias.Api/Sales/SaleDraftEndpoints.cs:22-25,95-176; src/Carnicerias.Web/src/app/features/pos/pos-page.spec.ts:285-300,911-954.
- Productos por unidad y por peso, con cantidad a tres decimales para peso, reserva de stock al guardar borrador y descuento al confirmar: src/Carnicerias.Api/Sales/SaleDraftEndpoints.cs:76-85,95-176; src/Carnicerias.Api/Sales/SaleConfirmationEndpoints.cs:225-243. El modelo de precio usa dos decimales: src/Carnicerias.Infrastructure/PlatformAccessDbContext.cs:901-923.
- Búsqueda POS por descripción/código principal/alternativo y ABM de códigos alternativos: src/Carnicerias.Api/Catalog/CatalogEndpoints.cs:93-111; src/Carnicerias.Api/Catalog/AdminProductCodeEndpoints.cs:13-18; src/Carnicerias.Web/src/app/features/admin/products-page.ts:240-285.
- Importación XLSX con plantilla, previsualización, aplicación e idempotencia para categorías, artículos con códigos alternativos, listas, clientes y stock: src/Carnicerias.Api/Imports/AdminExcelImportEndpoints.cs:20-40,60-110; src/Carnicerias.Api/Imports/AdminExcelWorkbook.cs:26-46; src/Carnicerias.Api/Imports/AdminExcelImportProcessor.cs:169-260.
- Cobro mixto con saldo restante, Mercado Pago QR/QR fijo/Point, cheque, efectivo, débito, crédito, transferencia, cuenta corriente y saldo a favor: src/Carnicerias.Web/src/app/features/pos/pos-page.ts:307-360; src/Carnicerias.Api/Sales/SaleConfirmationEndpoints.cs:115-180; src/Carnicerias.Web/src/app/features/pos/account-collection-dialog.ts:10-16,83-124. Clover está conectado para OAuth/consulta de dispositivos, pero no aparece como medio integrado en /api/pos/payment-gateways: src/Carnicerias.Api/Payments/IntegratedGatewayAvailabilityEndpoints.cs:12-34.

## Datos y reglas persistidas

El DbContext POS contiene 47 DbSet declarados (src/Carnicerias.Infrastructure/PlatformAccessDbContext.cs:9-95), repartidos entre platform_access, catalog_pricing, customers_credit, pos_sales, payments_cash e inventory. La evidencia del esquema es el modelo EF y 53 migraciones versionadas; no se comparó contra el esquema desplegado.

| Grupo | Entidades/tablas y relaciones observadas | Evidencia |
| --- | --- | --- |
| Identidad | Users, roles, permissions, role_permissions, user_assignments, companies, branches, pos_terminals, sessions y dispositivos por sucursal | src/Carnicerias.Infrastructure/PlatformAccessDbContext.cs:103-385 |
| Catálogo | categories, products, product_codes, price_lists, branch_price_lists, product_prices, product_cost_versions, product_tax_rules, tax_catalog_entries, other_tax_assignments e import operations | src/Carnicerias.Infrastructure/PlatformAccessDbContext.cs:385-396,594-862 |
| Venta/fiscal | sale_drafts y líneas, confirmed_sales y líneas, fiscal_documents; snapshot fiscal en líneas confirmadas | src/Carnicerias.Infrastructure/PlatformAccessDbContext.cs:862-1060; src/Carnicerias.Api/Sales/SaleConfirmationEndpoints.cs:193-222 |
| Cobro/cuenta | sale_payments, point_payment_intents, cash_ledger, cashier_shifts, customers, sale_charges, collection_receipts/payments/allocations/corrections y credit_applications | src/Carnicerias.Infrastructure/PlatformAccessDbContext.cs:396-594,1060-1161,1212-1236 |
| Stock/piezas | branch_inventory, inventory_movements, barcode_profiles, pieces; la pieza almacena origen, identificador, código y peso, pero no un estado de disponibilidad propio | src/Carnicerias.Infrastructure/PlatformAccessDbContext.cs:620-674,1166-1207; src/Carnicerias.Infrastructure/InventoryPiece.cs:13-66 |

El producto actual tiene modalidad peso/unidad, costo obligatorio positivo y sin tipo anatómico ni flag de venta sin stock (src/Carnicerias.Infrastructure/PlatformAccessDbContext.cs:675-697; src/Carnicerias.Api/Catalog/AdminProductEndpoints.cs:79-109). Los movimientos de stock distinguen saldo inicial, ajuste, venta y recepción de pieza (`src/Carnicerias.Infrastructure/BranchInventory.cs:3-9`); no compra/remito/transferencia/conteo/producción. El ledger de caja distingue apertura, cobro de venta, vuelto y cobranza/corrección de cuenta; no retiro (src/Carnicerias.Infrastructure/ConfirmedSale.cs:188-196).

## Servicios, integraciones, seguridad y scripts

- Fiscal: configuración ARCA por empresa/PFX, WSAA y WSFE, solicitud/reconciliación de CAE, PDF de factura y ticket serie/Hasar/ESC-POS. Evidencia: src/Carnicerias.Api/Fiscal/AdminArcaSettingsEndpoints.cs:19-22; FiscalDocumentEndpoints.cs:13-16,32-153; FiscalRequestBuilder.cs:12-86; src/Carnicerias.Pos/src/main.ts:91-165; src/Carnicerias.Pos/src/escpos-receipt.ts:64-175. Es homologación en el código actual; no se emitió nada durante H0.
- Pasarelas: Mercado Pago con intentos persistidos, consulta, cancelación y webhook; Clover OAuth, sondeo de comercio y dispositivos, sin cobro POS Clover observable: src/Carnicerias.Api/Payments/MercadoPagoPaymentEndpoints.cs:18-75; MercadoPagoWebhookEndpoints.cs:11; CloverOAuthEndpoints.cs:11-28; IntegratedGatewayAvailabilityEndpoints.cs:12-70.
- Dispositivos: la asignación por caja gobierna impresora y balanza serial; hay PDF/ESC-POS/Hasar y lectura de peso simple, no integración PLU ni ticket agrupado: src/Carnicerias.Pos/src/terminal-devices.ts; serial-scale.ts; main.ts:131-165.
- Seguridad: cookie HttpOnly, Secure y SameSite Strict, contexto empresa/sucursal/terminal, permisos verificados en endpoints, rate limit de rutas públicas y política Electron con isolation/sandbox y Node desactivado: src/Carnicerias.Api/Sessions/SessionEndpoints.cs:70-82; src/Carnicerias.Api/Security/OperationalAuthorizationFilter.cs:8-55; src/Carnicerias.Api/Program.cs:66-100; src/Carnicerias.Pos/src/security-policy.ts:5-13. El catálogo de permisos tiene inventory.stock.manage, catalog.manage, organization.manage, pos.account.charge/correct y pos.discount.apply; todavía no producción ni permisos de retiro/aprobación: src/Carnicerias.PlatformAccess/PlatformPermissionCatalog.cs:5-25; src/Carnicerias.Api/Users/UserEndpoints.cs:106-125.
- Arranque/operación: tools/Start-LocalPosApi.ps1, Start-RusticaManagedLab.ps1, Start-PosTerminal.ps1, Stop-LocalServices.ps1, Apply-LocalPosMigrations.ps1 y bootstrap de identidad/terminal. Guía existente: documentacion/despliegue/comandos-arranque-local.md. No se ejecutaron scripts de provisionamiento.

## Pruebas y límites de verificación

El repositorio tiene proyectos Carnicerias.ArchitectureTests, Carnicerias.IntegrationTests y Carnicerias.Central.Tests, además de pruebas Angular y Electron. En H0 pasaron 96/96 pruebas puras .NET ArchitectureTests, 205/205 pruebas Angular Web y 97/97 pruebas Electron. Pasaron además 7/7 pruebas puras seleccionadas de SaleAmountCalculatorTests y FiscalRequestBuilderTests. La suite completa IntegrationTests no se ejecutó: contiene pruebas que migran/reinician bases (tests/Carnicerias.IntegrationTests/PlatformAccessDatabaseTests.cs:34,116; CashierShiftEndpointTests.cs:41,216), prohibidas para esta auditoría. Tampoco hubo pruebas E2E con dos cajas, ARCA/MP real, hardware o consulta de la base.

Los resultados acreditan compilación y contratos cubiertos por esas pruebas; no acreditan que todos los flujos nuevos estén completos ni que la instalación actual esté sincronizada con el código. Se separan en la matriz los bugs demostrables por recorrido de código de las hipótesis que requieren reproducción controlada.

## Adenda post-H0: contraste de las decisiones del PO

Esta adenda **no cambia el estado observado** de H0 ni afirma una prueba nueva; sitúa las respuestas de `DECISIONES_PO_H0.md` frente a las piezas existentes. La matriz y el plan enlazados contienen el alcance por ID, aceptación y secuencia. Q2–Q17 están cerradas; Q1 conserva una aclaración del filtro del cierre anterior. El encabezado «17/17 preguntas resueltas» del archivo de decisiones contradice esa reserva explícita; el registro `PREGUNTAS_AL_PO.md` la documenta.

| Área | Base que se reutiliza | Cambio necesario por la decisión; estado actual |
| --- | --- | --- |
| Caja/turnos | `CashierShiftEndpoints`, `CashLedgerMovement`, pantalla POS y lista histórica | Q1 requiere mostrar cajero/cierre previo según filtro pendiente; Q7/Q8 exigen retiro con aprobación, reporte/snapshot/impresión/PDF, aún no presentes. |
| Catálogo/ventas | `CatalogProduct.Code`, alternativos, `ProductCostVersion`, borradores A/B/C/D, peso/unidad | Q2 evita código interno nuevo; Q3 exige formato/entrada uniforme; Q4 exige costo nulo contra API/CHECK; Q11 exige negativo común contra `OnHand >= 0` y reserva vigente; piezas trazables quedan estrictas. |
| Cobro/cuenta corriente | `PaymentSettlement`, MP persistido, cuenta corriente y saldo restante | Q6 reordena el momento de iniciar cargo y requiere estado pendiente recuperable/conciliación sin doble cobro; hoy MP puede iniciarse antes de confirmar venta. |
| Fiscal | Ficha local, selector de comprobante, WSFE/CAE y snapshots parciales | Q5 suma consulta CUIT autorizada con fallback manual validado; Q9 mantiene el redondeo existente; Q12 pide snapshot fiscal futuro completo y registro visible de incompletos sin recalcular historia. |
| Stock/trazabilidad | Ajuste idempotente, recepción de pieza, importador, ID/peso/origen y búsqueda POS | Q10/Q16 requieren estado y exclusión de reserva; Q13 remitos sin tránsito; Q14 conteo/aprobación; Q15 presentación de compra sin conversión POS. |
| Producción | Angular admin, permisos y ledger de stock | Q17 fija módulo en admin y rol Producción; todavía no hay rutas, entidades ni flujo de orden/cierre. El negativo de insumo común es independiente del flag de venta de Q11. |

En esta revisión documental no se ejecutaron scripts, tests ni consultas a la base. `carnicerias_test_visual` sigue siendo la única base de aplicación autorizada; las pruebas de integración que crean/reinician otra base permanecen excluidas. La lectura simple de peso de balanza se preserva; PEND-01/PEND-02 no se implementan.
