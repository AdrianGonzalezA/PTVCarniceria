# Consulta de CUIT reales y facturación de prueba

Implementado el 07/12/2026. La consulta del padrón puede usar producción con certificado propio por empresa. La facturación electrónica sigue en homologación, con sus credenciales anteriores.

## Configurar

1. Ingresar con permiso de administración a **Configuración → Consulta de CUIT reales**; también hay un enlace desde la configuración de ARCA.
2. Indicar el **CUIT/CUIL representado** autorizado en ARCA para el servicio **ws_sr_constancia_inscripcion** y el alias del certificado productivo.
3. Elegir el archivo **PFX/P12** con clave privada (hasta 1 MB), escribir su contraseña y activar la consulta real.
4. Guardar. Se muestran sujeto y vigencia del certificado, sin devolver la contraseña ni su contenido.
5. Escribir un CUIT válido y pulsar **Probar consulta**. La prueba consulta datos reales de solo lectura: no modifica clientes ni genera comprobantes. Guardar el PFX no confirma por sí solo la autorización de ARCA.

La contraseña se limpia tras cada intento de guardado; debe escribirse nuevamente si el intento falla. Certificado y contraseña se guardan cifrados y separados de la configuración de facturación. No ingresar la clave fiscal del portal.

## Uso en caja

En **Cliente** solo se elige Consumidor final u Otro. En **Comprobantes** se busca la ficha y se ingresan identificación, datos fiscales y contacto. Actualizar desde ARCA usa el padrón real cuando está habilitado. Si este falla, se permite completar manualmente y no se cambia silenciosamente a datos de homologación. Si se desactiva explícitamente la consulta real, se conserva el padrón de homologación usado antes.

Los datos fiscales válidos actualizan la ficha; email y teléfono se conservan y se editan manualmente. La copia de datos guardada en una compra previa no cambia. La configuración del padrón no cambia punto de venta, emisor, certificado ni ambiente de emisión de facturas.

## Estado y validación

PFX real pendiente de carga por el usuario: todavía no se verificó la relación ni se consultaron CUIT productivos. Se probaron las rutas y separación de ambientes mediante certificados ficticios y HTTP simulado, sin crear bases adicionales. La aceptación visual corresponde al usuario.

Nueva migración aditiva: **20261207182218_AddIndependentArcaRegistrySettings**. Solo agrega una tabla; respaldo y evidencia local en **.local-backups/registry-production-migration-verification-20261207.json**. No contiene un certificado inicial ni copia el de homologación.

Fuentes oficiales consultadas: [WSAA](https://www.arca.gob.ar/ws/documentacion/wsaa.asp) y [padrón, manual v4.1](https://www.arca.gob.ar/ws/WSCI/manual_ws_sr_ws_constancia_inscripcion.pdf).

Verificación final: 329 pruebas Web, 139 de arquitectura y 25 pruebas puras de WSAA/padrón/caché aprobadas; lint y compilación Web correctos (avisos previos SCSS/CommonJS). Respaldo verificado: 1184648 bytes, SHA-256 `300e6581f2d70d9bf0a9a19b9322987104007e0def5ff8a8d70167463127e2c8`. Huellas de emisor fiscal, clientes y ventas iguales antes y después. API responde healthy y rutas administrativas rechazan sin sesión con 401. Caja 1 reabierta con perfil caja-rustica-a, sin inspección de ventanas.
