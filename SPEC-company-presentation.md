# Datos e identidad de empresa

- Configuración de la empresa vigente, con permiso organization.manage y aislamiento por empresa.
- Nombre comercial, razón social existente, domicilio comercial, teléfono, correo y sitio. Datos fiscales leídos de ARCA con acceso para editarlos allí; no duplicar identidad fiscal ni certificados.
- Dos logos PNG independientes, quitables, máximo 1 MiB y 2048×2048 px. Recomendar pantalla 512×512 transparente y ticket monocromo 384 px (58 mm) o 576 px (80 mm). Vista previa y dimensiones reales.
- Persistencia en la misma base, con actor/fecha y detección de edición concurrente.
- Encabezados compartidos de operación/administración e ingreso de Electron vinculado; SuperAdmin conserva identidad del sistema.
- Logo y nombre comercial en tickets/facturas PDF y raster ESC/POS. Serial de texto y controladora fiscal conservan las limitaciones de su controlador.
- Carga local PNG; sin SVG ni URL remota. Comprobar firma, dimensiones y CRC. No capturar ni manejar ventanas de la caja para validar, según AGENTS.md.
