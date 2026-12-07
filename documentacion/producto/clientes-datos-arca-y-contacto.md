# Clientes, consulta ARCA y datos para facturar

Revisión y desarrollo: 07/12/2026. Confirmado por el usuario durante el desarrollo.

## Comparación de otros sistemas

| Sistema | Comportamiento documentado | Aplicación al POS |
|---|---|---|
| Xubio | Ficha con identificación, nombre o razón social, condición IVA, dirección, teléfono y email; consulta de datos en ARCA. | Separar identificación fiscal de contacto. |
| Contabilium | Completa datos desde padrón y permite carga manual cuando no hay respuesta; email de facturación. | Permitir completar y corregir sin depender de la consulta. |
| Alegra Argentina | Contacto con documento, nombre y dirección; correos y teléfonos opcionales; edición desde contactos. | No volver obligatorios los datos de contacto para toda compra. |

Fuentes oficiales de producto consultadas el 07/12/2026:
- [Xubio: alta de clientes](https://ayuda.xubio.com/es-ar/como-ingreso-nuevo-cliente/)
- [Contabilium: clientes](https://ayuda.contabilium.com/hc/es/articles/360012975534--C%C3%B3mo-agrego-clientes-en-Contabilium)
- [Alegra Argentina: contactos](https://ayuda.alegra.com/arg/crea-o-importa-contactos)

## ARCA y campos

El padrón utilizado es ws_sr_constancia_inscripcion, método getPersona_v2. Usa homologación mientras no se habilite el padrón productivo independiente; [configuración de CUIT reales](consulta-cuit-reales.md). La emisión de comprobantes conserva homologación. Permite recuperar datos generales de identidad y domicilio, e información de inscripción, actividades, impuestos y regímenes. Su esquema documentado no incluye email ni teléfono del contribuyente: estos se cargan manualmente, no se inventan ni se consideran obtenidos del padrón. Fuente: [manual oficial v4.1](https://www.arca.gob.ar/ws/WSCI/manual_ws_sr_ws_constancia_inscripcion.pdf).

Se incorporan Email (254), Phone (40), FiscalDocumentType (8), FiscalPostalCode (16), ArcaDataJson (constancia estructurada, sin token/firma), ArcaUpdatedAtUtc y ProfileUpdatedAtUtc. Los nombres y apellidos devueltos se conservan en la constancia; el nombre completo sirve para buscar por cualquiera de sus palabras. Se conserva la identidad y el código existentes.

La consulta deja de cortar anticipadamente por tener ficha local: al solicitar actualizar, consulta ARCA y utiliza primero los datos fiscales válidos que devuelve. Los campos ausentes no borran los previos, y condiciones ambiguas no se confirman automáticamente. La actualización se hace mediante POST con control de origen, transacción y revisión de cambios concurrentes. El GET de compatibilidad consulta sin persistir. Correos, teléfonos y crédito se conservan; las altas no habilitan cuenta corriente.

## Pantallas y circuito

**Administración → Configuración → Clientes → Nuevo / Editar:** correo, teléfono, tipo de documento, código postal y botón Actualizar desde ARCA, además de la ficha fiscal previa. Campos editables; si la consulta no responde se completa manualmente.

**Caja → Finalizar compra → Cliente:** elegir únicamente Consumidor final u Otro y continuar. No se piden datos en este paso.

**Comprobantes:** búsqueda parcial desde tres caracteres y 250 ms, o botón Buscar, por nombre/apellido, documento, código, email y teléfono. La búsqueda local admite varias palabras aunque se escriban en otro orden; documento con guiones se normaliza. La selección trae contacto y ficha. CUIT / CUIL sigue disponible para consulta.

**Comprobantes:** revisar/corregir datos fiscales y contacto, actualizar desde ARCA o guardar ficha. Continuar guarda una ficha nueva o corregida cuando hay datos y cumple las condiciones necesarias. Una respuesta tardía no pisa campos editados mientras consultaba; una ficha cambiada por otra sesión se informa para recargarla.

**Consumidor final:** email obligatorio únicamente si se marca que solicita copia por correo; nombre y teléfono opcionales. Documento según el importe y condición. ARCA publica identificación desde $10.000.000 y permite nombre/domicilio no requeridos; no se exige CUIT solo por dejar email. Fuente vigente consultada: [datos de comprobantes ARCA](https://www.arca.gob.ar/fe/emision-autorizacion/datos-comprobantes.asp). RI, monotributista y exento mantienen los datos fiscales identificados necesarios.

La venta guarda una copia de RecipientEmail, RecipientPhone, EmailCopyRequested y RecipientDocumentType; el cobro recuperado conserva esos datos y el identificador de idempotencia los incluye. Se distinguen CUIT, CUIL, CDI y DNI para el armado fiscal. Cambios futuros en el cliente no alteran esta copia de compra. **El correo de destino queda preparado; el servicio que efectivamente envía email sigue pendiente.** No se envió ningún mensaje.

## Validación y despliegue

137 pruebas de arquitectura, 324 Web y 121 Electron aprobadas. Se verificaron además 8 pruebas puras de armado fiscal y 10 de selección/validación de comprobante. Se ejecutó además la clase pura ArcaRegistryClientTests (16 pruebas de XML simulado, sin bases). Lint y compilaciones correctos; avisos previos SCSS/CommonJS conservados sin relajar límites. La compilación CustomerProfile evita tocar los archivos bloqueados por el servicio Release anterior; no es otra base.

Migración aditiva: 20261207172023_AddCustomerContactAndReceiptRecipient. Solo columnas nuevas; conservación de fichas y ventas anteriores contrastada por huellas excluyendo las columnas agregadas. Respaldo y evidencia en .local-backups/customer-contact-migration-verification-20261207.json. La aceptación visual de la caja corresponde al usuario: no se inspeccionaron ventanas ni se realizaron ventas o impresiones de prueba.

Respaldo previo verificado: 1183428 bytes, SHA-256 `50a49233e66efb650d92be536b0437e204137daae22825bc2b7b3e14418090b5`. Se conservaron cinco clientes y 99 ventas anteriores con huellas iguales antes y después de aplicar la migración (excluyendo columnas nuevas).

Corrección del 07/12/2026: seleccionar una ficha de consumidor final sin condición fiscal guardada conserva la condición Consumidor final y las opciones Factura B, Ticket fiscal B y Ticket no fiscal. Datos y búsqueda concentrados en Comprobantes; el CUIT válido consulta desde ese paso. Dos pruebas de regresión y 329 Web aprobadas.
