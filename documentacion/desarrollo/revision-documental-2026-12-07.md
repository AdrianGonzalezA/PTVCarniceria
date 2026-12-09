# Revisión y organización documental · 07/12/2026

## Alcance y evidencia

Se revisaron README, manual de usuarios, inventario funcional, arquitectura, comandos de arranque, reglas del repositorio y planes generales. Se inventariaron 174 archivos Markdown mediante la búsqueda del repositorio; inventariar no equivale a releer ni certificar todos sus contratos. Base Git: `0a73a73`, rama `feature/ui-v2`, repositorio no superficial. Había modificaciones y archivos sin seguimiento anteriores, que se conservaron.

El historial confirma que `06-limites-y-problemas-frecuentes.md` tuvo su último cambio en `fd27f764` y el flujo de transferencias cambió después en `332c1b02`; `git merge-base --is-ancestor` confirmó el orden. Ese desfase fue una señal para revisar las afirmaciones contra el código. La fecha de un documento no fue usada como prueba de implementación. El inventario funcional estaba sin seguimiento, por lo que no tiene una comparación histórica Git concluyente.

## Diferencias corregidas

| Tema | Referencia anterior | Fuente que sustenta la corrección |
| --- | --- | --- |
| Cierre de turno | El README y límites afirmaban que no existía arqueo; faltaba explicar contado/entregado. | [API de turnos](../../src/Carnicerias.Api/Inventory/CashierShiftEndpoints.cs), [pantalla POS](../../src/Carnicerias.Web/src/app/features/pos/pos-page.html), cálculo del fondo en [POS](../../src/Carnicerias.Web/src/app/features/pos/pos-page.ts). Hay conteo, entrega, diferencia e informe; no se declara terminado un circuito de resolución de diferencias. |
| Balanza y unidades | README instruía Leer balanza y arquitectura/inventario mantenían piezas opcionales. | [POS](../../src/Carnicerias.Web/src/app/features/pos/pos-page.ts), [plantilla](../../src/Carnicerias.Web/src/app/features/pos/pos-page.html) y [evidencia de laboratorio](integracion-balanzas-kretz-laboratorio.md). Lectura automática, excepción con PIN tras fallas, sin peso en unidad ni piezas opcionales. |
| QR y PLU | Faltaba consolidar la lectura virtual y sus restricciones. | [Emulador](../../src/Carnicerias.Pos/src/emulator-main.ts), [generador](../../src/Carnicerias.Pos/src/kretz-emulator.ts) y registro del 17/11. QR de 3–6 cortes y carga del QR vigente en POS. |
| Retiro de efectivo | Inventario conservaba solo la solicitud con aprobación administrativa. | [API de retiros](../../src/Carnicerias.Api/Inventory/CashWithdrawalEndpoints.cs), POS y [autorización presencial](retiros-presenciales-pin-20261117.md). Disponible visible y PIN; se mantienen pendientes antiguos. |
| Usuarios | Manual/README negaban alta de otros administradores. | [Pantalla de usuarios](../../src/Carnicerias.Web/src/app/features/users/users-page.html) y [API](../../src/Carnicerias.Api/Users/UserEndpoints.cs): cajero, administrador de empresa y producción; permisos configurables acotados. |
| Dispositivos y PDF | Límites decía que faltaba parametrización; README ubicaba PDF en el perfil. | [Organización](../../src/Carnicerias.Web/src/app/features/admin/organization-page.html) y [Electron](../../src/Carnicerias.Pos/src/main.ts): catálogo/asignación por caja, controlador virtual/ESC-POS y PDF en Descargas. |
| Stock, recepción y remitos | Manual no cubría recepción de mercadería ni transferencias; stock tenía descripción agregada antigua. | [Existencias](../../src/Carnicerias.Web/src/app/features/admin/stock-page.html), [recepción](../../src/Carnicerias.Web/src/app/features/admin/inventory-receipts-page.html), [transferencias](../../src/Carnicerias.Web/src/app/features/admin/inventory-transfers-page.html) y [destino](../../src/Carnicerias.Web/src/app/features/admin/inventory-transfer-receipts-page.html). |
| Planes antiguos | Algunos planes presentaban capacidades implementadas como un incremento futuro. | Marcados como referencia histórica; no se alteraron casillas ni se declaró aceptado el piloto I24. |

## Organización aplicada

Se creó [un índice de documentación](../README.md) y [la guía de demo del 11/12](../producto/demo-cliente-2026-12-11.md). Se trasladaron **32 informes fechados de avances/resultados/preflight** a [histórico](../historico/README.md), conservando contenido y fecha, identificándolos como históricos y reparando sus enlaces internos y las referencias entrantes en Markdown. Las guías de arranque y despliegue continúan accesibles desde el índice.

Las especificaciones, decisiones, diseños, evidencias I24, material del cliente y el registro de tiempos se conservan identificados por su función. No se dedujo que un archivo era prescindible solo por ser antiguo. Los hechos históricos y conteos de pruebas no se reescribieron como resultados de diciembre.

## Verificación y pendientes

Esta ronda es documental: se contrastó con código e historial y se revisan los enlaces y diferencias antes de terminar. No se ejecutaron ventas, retiros, migraciones, restauraciones ni pruebas de integración. Los conteos previos de 308 Angular, 112 Electron y 126 de arquitectura corresponden a la evidencia de noviembre, no a una suite corrida ahora.

El usuario confirmó Caja 1 levantada y pidió hacerse cargo de validar ventanas hasta disponer de una computadora dedicada para agentes. Esa preferencia queda en AGENTS.md; no se hicieron nuevas inspecciones de interfaz después de su indicación. El ensayo del recorrido de venta y cierre, la lectura de Caja B, hardware concreto, pasarelas y el resto del piloto I24 siguen explícitamente pendientes.

La revisión es interna, basada en el repositorio; no se recertificaron reglas fiscales externas ni condiciones comerciales de proveedores. Antes de entregar documentación definitiva al cliente, incorporar los resultados del ensayo y adaptar nombres, dispositivos y procedimientos a su instalación.

### Comprobación de enlaces

La revisión previa cubrió enlaces locales de los 174 Markdown inventariados y de los documentos nuevos: no se detectaron destinos locales nuevos ausentes después de resolver los traslados. Se conservaron 15 referencias relativas preexistentes del aviso de licencias PeachPDF que apuntan al árbol de su fuente externa y no existen en este repositorio; no se alteró el contenido legal ni se inventaron destinos. Los enlaces HTTP externos no se comprobaron en esta ronda.
