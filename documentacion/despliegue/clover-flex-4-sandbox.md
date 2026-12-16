# Clover Flex 4 — puesta en marcha sandbox

16/12/2026. Trabajo en feature/ArquitecturaNubeSASS. Usuario dispone del Flex4, modo desarrollador y asociación sandbox. Alcance confirmado: **terminal de cobro de una caja Windows**; ejecutar RI POS completo en Android queda para otra etapa.

## Estado comprobado

Código existente: configuración OAuth sandbox por empresa, renovación protegida, consulta de comercio y listado de dispositivos. No hay intención de pago Clover, asignación por caja ni confirmación integrada de venta. El endpoint de disponibilidad sólo ofrece Mercado Pago. En SaaS CloudTenantRoutingMiddleware rechaza rutas Clover porque el callback actual es global y no identifica tenants con seguridad. No quitar ese bloqueo sin reemplazar el mecanismo.

El equipo muestra al usuario Ventas1.0-546. Esto no verifica presencia ni ejecución de Cloud Pay Display. El usuario cree que usa el mismo comercio sandbox; falta contrastar MerchantID e inventario. ADB local disponible en Android/Sdk/platform-tools, pero adb devices no encontró equipos; no se cambió configuración ni se instaló APK. Para Cloud Pay Display no se requiere USB: sí conexión del dispositivo y caja con Clover Cloud.

## Preparación física pendiente del usuario

1. En el Flex, buscar **Cloud Pay Display** en Más herramientas/App Market. Instalarla si está disponible, abrirla y pulsar Start/Iniciar hasta la pantalla de bienvenida.
2. Si no aparece, registrar el mensaje y la región/comercio del Dev Kit; no sustituir por una APK de terceros ni por otro producto Pay Display sin confirmar el transporte.
3. Contrastar el MerchantID del sandbox con el configurado en RI POS; nunca enviar App Secret, tokens ni datos de tarjeta por chat.
4. Comprobar Remote Application ID (RAID) de la aplicación semiintegrada. Es distinto del AppID OAuth y del DeviceID. Elegir el dispositivo devuelto por el comercio, sin copiar el identificador de una caja diferente.

## Orden de implementación y aceptación

- [x] Confirmar uso como postnet, no cliente Android autónomo.
- [ ] Verificar Cloud Pay Display iniciado y comercio/RAID/dispositivo correctos.
- [ ] Adaptar OAuth/callback al aislamiento SaaS y verificar rechazo de state reusado, empresa ajena y configuración cambiada.
- [ ] Asignar dispositivo a caja desde administración, con permisos y restricción de exclusividad.
- [ ] Probar conexión y mensaje sin transacción financiera. Distinguir conectado de listo para cobrar.
- [ ] Persistir intención y referencia externa antes del envío. Mantener ID al reintentar y estados inciertos consultables; impedir cobro simultáneo con MP y cambios de importe durante una solicitud activa.
- [ ] Implementar envío/consulta/cancelación y comprobación por API del comercio de importe, moneda, referencia y estado. Evento de dispositivo no basta para confirmar venta.
- [ ] Confirmación de venta, stock y caja una sola vez, incluyendo efectivo combinado y recuperación de tickets tras reinicio.
- [ ] Prueba física sandbox de aprobado, rechazado, cancelado, timeout, respuesta perdida/reinicio, doble clic y pago mixto. No marcar aprobadas simulaciones como prueba real.

Usar ARS; acordar parámetros regionales de cuotas y pantalla de factura. No inventar número ARCA antes de que exista. Cloud Pay Display se mantiene como primera modalidad aprobada. La documentación REST Pay y Remote Pay no debe mezclarse: validar soporte regional/transporte antes de elegir implementación; el Remote Pay Cloud SDK documenta Latin America y requiere RAID.

## Fuentes oficiales consultadas el 16/12/2026

- [Cloud Pay Display: instalación e inicio](https://docs.clover.com/dev/docs/configuring-a-cloud-connection).
- [Remote Pay Cloud: configuración, RAID, estados y venta](https://docs.clover.com/dev/docs/cloud-sdk-v3).
- [Compatibilidad de Pay Display por región](https://docs.clover.com/dev/docs/pay-display-apps-support-matrix-by-devices-and-regions).
- [Parámetros regionales Argentina](https://docs.clover.com/dev/docs/regional-extras).

npm informa remote-pay-cloud4.1.2 y remote-pay-cloud-api4.0.5. Sólo se consultó metadata; no se añadieron dependencias ni se modificaron lockfiles compartidos. No se enviaron mensajes al Flex, pagos, cancelaciones ni consultas autenticadas a Clover en este diagnóstico. No hay integración física declarada como aprobada.

[Backlog de pagos existente](../../tasks/clover-multi-gateway-todo.md). [Especificación](../../SPEC-multiple-payment-gateways.md).
