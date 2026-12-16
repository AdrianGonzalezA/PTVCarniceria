# Continuidad offline SaaS — estado de implementación

16/12/2026. Feature ArquitecturaNubeSASS. V1 implementada, desplegada y empaquetada0.3.0; main intacta.

- [x] O1 Estado de conectividad visible: red, sesión, credencial, almacenamiento y errores TLS diferenciados; ARCA no se interpreta como caída del SaaS.
- [x] O2 Catálogo/precios/IVA/códigos y asignaciones locales cifrados, permiso ligado a identidad/apertura, límites y fallo seguro ante corrupción. Borrador recuperable.
- [x] O3 Journal durable con UUID, secuencia, escritura atómica/fsync, reintento y acuse durable. Pruebas de concurrencia, disco lleno, corrupción y reinicio.
- [x] O4 Recepción transaccional/idempotente en cloud. Reenvío real tras respuesta perdida sin duplicar efectivo/stock; aislamiento entre empresas comprobado. Cobertura unitaria de contenido distinto.
- [x] O5 Política explícita V1: efectivo/CF, permiso temporal, tope por venta, precios protegidos, copia local no fiscal y emisión ARCA posterior pendiente. Stock provisional genérico; no medios externos ni piezas protegidas.
- [ ] O6 Ampliar conciliación entre dos cajas desconectadas, resolución administrativa, bandeja específica, recuperación desde respaldo y prueba simultánea real. Ya se verificaron dos ventas en una caja, reinicio y recuperación automática; no equivale al escenario completo multicaja.

La prueba mutable autorizada dejó dos ventas ficticias en Torito y la caja de prueba cerrada/cajero inactivo. No se creó base Windows ni se afectó La Rústica. No descartar perfiles con pendientes. V1 no incorpora tickets online de resultado incierto al carrito offline.

[Uso, límites y evidencia](../documentacion/producto/continuidad-offline-saas.md). [Roadmap](../documentacion/arquitectura/roadmap-saas-nube-y-continuidad.md). [Instalador](../documentacion/despliegue/pos-saas-instalador-activacion.md).
