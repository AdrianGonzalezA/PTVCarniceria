# Datos de empresa y logos — La Rústica

Actualizado: 07/12/2026.

## Uso

Ingresar en **Administración → Configuración → Datos de la empresa y logos**, con permiso de administración de organización. Se guarda por empresa: nombre comercial, razón social, domicilio comercial, teléfono, correo y sitio web. Los campos de contacto de La Rústica quedan vacíos hasta contar con datos confirmados.

Los datos fiscales se muestran desde la configuración ARCA; su enlace permite editarlos allí. Cambiar la marca no cambia los importes ni los datos fiscales de ventas emitidas. Las reimpresiones muestran la marca vigente.

- Pantalla: PNG transparente recomendado de **512 × 512 px**. Se conserva la proporción.
- Impresión: diseño negro y simple sobre fondo transparente o blanco; **384 px de ancho para 58 mm** o **576 px para 80 mm**. El sistema adapta proporcionalmente el original, hasta 192 px de alto en ESC/POS.
- Cada archivo admite hasta **1 MiB** y **2048 × 2048 px**. PNG estándar de 8 bits sin entrelazado; no SVG ni direcciones externas. La pantalla muestra las dimensiones reales.
- Se pueden cargar y quitar los dos logos de forma independiente. Guardar aplica los cambios al encabezado de la sesión actual; las otras sesiones los reciben al consultar nuevamente la sesión o reabrir.
- Los PDF y las térmicas ESC/POS incluyen el logo de impresión. La salida de texto conserva el nombre comercial; una controladora fiscal conserva las capacidades propias de su equipo. No se envió una impresión física durante la verificación.

## Marca asignada

Original seleccionado: [la-rustica-logo-v1.png](../../tools/data/branding/la-rustica-logo-v1.png), PNG transparente de 1254 × 1254 px, 313981 bytes. Está asignado a pantalla e impresión de La Rústica, sin modificar otras empresas. [Vista previa sobre blanco](../../tools/data/branding/la-rustica-vista-previa-v1.png).

Creación: herramienta integrada de generación de imágenes, modalidad generación de logo. Dirección de diseño: marca monocroma para una carnicería argentina tradicional, cabeza bovina, texto exacto LA RÚSTICA con acento, formas simples y legibles, tinta negra, fondo transparente, sin fotografías, sin sombras. Se conserva el original generado; la vista previa blanca solo facilita su consulta.

## Implementación y seguridad

Perfil en `platform_access.company_presentations`, separado de la identidad fiscal. API GET/PUT `/api/admin/company-profile`, restringida a `organization.manage` y empresa de la sesión; control de origen y de edición concurrente. Validación de límites, estructura PNG, CRC y descompresión acotada. Los certificados fiscales no forman parte de esta respuesta. La marca de terminal solo se entrega con una credencial de terminal activa. La marca de sesión se renueva al ingresar/cambiar contexto; la bienvenida conserva la marca de su terminal aunque llegue después un 401 de sesión.

Migración aplicada a la única base autorizada `carnicerias_test_visual`: `20261207153719_AddCompanyPresentation`; solo agrega tabla y relaciones. Respaldo previo `.local-backups/rustica-before-company-branding-20261207.dump`: 634627 bytes; SHA-256 `267fd0d1757df48c31f9725eb0dc5a7139da3b54824a6a3652b0826e9e49c229`; catálogo de restauración comprobado. Inicializador reproducible `node tools/Assign-RusticaBranding.cjs`, después de respaldo y migración: no sobreescribe perfiles existentes.

## Verificación

322 pruebas Web, 130 de arquitectura y 115 Electron aprobadas; compilaciones del servidor, Web y Electron correctas. Lint Web aprobado. Se conserva el aviso existente de tamaños SCSS y dependencias CommonJS; no se relajaron límites. Prueba local `company-branding-smoke.cjs`: credencial existente de Caja A, empresa correcta, ambos PNG válidos, HTML y raster térmico 58/80 mm. API de perfil sin sesión rechaza con 401. Sin creación de otra base, sin ventas de prueba, sin capturas ni inspección de ventanas. Validación visual y papel real a cargo del usuario.
