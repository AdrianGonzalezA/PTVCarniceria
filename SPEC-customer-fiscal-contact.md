# Ampliación de ficha de comprador y sincronización ARCA

Alcance confirmado por el usuario el 07/12/2026. Continúa SPEC-customers-credit.md y SPEC-pos-checkout.md.

Objetivo: una ficha editable del comprador tanto en Administración → Configuración → Clientes como al facturar. Email y teléfono manuales; identidad, domicilio y condición fiscal desde ARCA cuando están disponibles. Búsqueda local por documento, nombre/apellido y contacto.

Orden: ficha persistente/contactos → consulta/actualización ARCA → edición/búsqueda en caja y validación por condición. Se conservan UUID y códigos existentes, cuenta corriente, ventas y datos fiscales históricos.

Criterios: consultar ARCA aunque haya ficha local; prevalecen campos válidos y no vacíos de ARCA; no borrar datos por error/incompletitud ni reemplazar correcciones que ocurrieron durante la consulta. Consultar requiere acción del operador; persistir cambios desde un POST con origen validado. Nuevas fichas no habilitan crédito. Datos adicionales de la constancia se conservan sin tokens ni firmas. Email y teléfono nunca se atribuyen al padrón A5, que no los devuelve.

Consumidor final: email obligatorio únicamente si pide copia por correo; nombre y teléfono opcionales; documento obligatorio por importe según regla vigente ARCA. Los demás receptores deben completar los datos fiscales necesarios antes de continuar. Si ARCA falla y no hay ficha, se permite alta y corrección manual. Los comprobantes conservan una copia de los datos usados. Preparar email de destino no equivale a enviar: el servicio de envío no está en este cambio.

Pruebas: xUnit arquitectura/unidades sin bases adicionales; Angular con vitest-shared-pc.config.mts; Vitest Electron; build API/Web/Electron y lint. Backup de carnicerias_test_visual antes de la migración. No inspeccionar ventanas; el usuario valida la caja.

Comandos: dotnet test tests/Carnicerias.ArchitectureTests --configuration Release; npm test --prefix src/Carnicerias.Web -- --watch=false --runner-config=vitest-shared-pc.config.mts; npm run electron:test --prefix src/Carnicerias.Pos.
