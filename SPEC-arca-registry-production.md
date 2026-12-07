# Consulta de padrón productivo con certificado independiente

Alcance autorizado el 07/12/2026: el usuario habilitó ws_sr_constancia_inscripcion y confirmó que dispone de PFX. Se prepara carga en el POS; no se ha recibido ni probado su certificado.

- Configuración de padrón propia por empresa, con identificación representada, activación explícita, PFX/contraseña cifrados y metadatos de vigencia. No requiere punto de venta. Ruta administrativa nueva, sin campos del emisor fiscal ni capacidades de facturación productiva.
- Facturación WSFE y su autenticación por defecto siguen fijadas a homologación y conservan las credenciales existentes. La entrada productiva de WSAA permite exclusivamente solicitar ticket de padrón.
- Cache de tickets separada por ambiente, empresa, identificación, certificado y servicio.
- Sin padrón productivo habilitado se conserva la consulta de homologación. Con producción habilitada pero inválida/inaccesible se informa fallo y se permite completar manualmente: no se reemplaza silenciosamente por datos ficticios.
- Probar consulta es una operación de lectura y no modifica clientes ni emite comprobantes. Las consultas normales mantienen el guardado de ficha autorizado previamente.
- PFX solo en cuerpo acotado a 1,5 MB, archivo hasta 1 MiB; clave privada y fechas comprobadas. No se muestran ni devuelven PFX, contraseña, token o firma. Control de origen, permisos de organización, empresa de sesión y edición concurrente.
- Nueva pantalla Configuración → Consulta de CUIT reales, enlazada también desde ARCA. Selección de PFX, contraseña de ingreso único, identificación representada, activar y Probar consulta. El ingreso de clave fiscal del portal no forma parte del sistema.

Verificación: xUnit arquitectura y clases puras de WSAA/padrón con HTTP simulado, Angular, lint/build, backup y migración en carnicerias_test_visual. No crear otras bases ni inspeccionar ventanas. Prueba real pendiente de carga del usuario.

Fuentes: https://www.arca.gob.ar/ws/documentacion/wsaa.asp y https://www.arca.gob.ar/ws/WSCI/manual_ws_sr_ws_constancia_inscripcion.pdf . WSAA productivo https://wsaa.afip.gov.ar/ws/services/LoginCms ; padrón productivo https://aws.arca.gob.ar/sr-padron/webservices/personaServiceA5 .
