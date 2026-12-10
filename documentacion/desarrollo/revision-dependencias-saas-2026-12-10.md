# Revisión de dependencias del laboratorio SaaS — 10/12/2026

Ámbito: lockfiles existentes de Carnicerias.Pos y Carnicerias.Web. No se agregaron paquetes npm ni se cambiaron versiones para desplegar Torito. Los informes JSON completos están en .local-backups/clouddev, fuera de Git.

| Instalación | Críticas | Altas | Moderadas | Bajas | Total |
| --- | --- | --- | --- | --- | --- |
| POS | 1 | 6 | 5 | 0 | 12 |
| Web | 1 | 7 | 13 | 1 | 22 |

Son conteos de paquetes afectados, con avisos transitivos que pueden repetirse; no equivalen a 34 ataques independientes. npm audit terminó con código 1 por hallazgos. No se afirma auditoría limpia ni aceptación productiva.

## Evaluación de alcance

| Grupo | Exposición en este despliegue | Decisión |
| --- | --- | --- |
| cross-spawn crítico | Cadena de herramientas de desarrollo/empaquetado de Windows; no incluido en la imagen API .NET. Herramientas nuevas usan child_process con ejecutable/argumentos separados y rutas controladas, sin shell para entrada del cliente | No actualizar node_modules compartidos antes de la demo. No procesar comandos ni proyectos de terceros con ese tooling. Revisar corrección aislada el 11/12 después de la demo |
| Angular Router alto, SSR | El aviso requiere renderizado del lado servidor. Torito sirve archivos estáticos desde ASP.NET; no hay @angular/ssr, main.server ni servidor de renderizado en el paquete | No alcanzable por la ruta SSR de los avisos en esta topología. Actualización de parche en el trabajo de dependencias posterior a la demo |
| Electron alto, eMudhra | El backend de caja queda limitado al certificado hoja esperado, con SAN y vigencia; no basta una cadena emitida por la CA afectada. Navegación externa del POS está bloqueada por su política existente | Mitigación acotada al laboratorio actual. No declarar el motor corregido; actualizar Electron en salida/instalación aislada antes de producción |
| Vite, Vitest/mocker, MCP de Angular CLI, Zod, source-map-js, ws, undici, tar, glob y minimatch | Principalmente herramientas de compilación, pruebas y empaquetado. El Linux no ejecuta Node, Vite, ng serve ni MCP; recibe artefactos estáticos y .NET. El despliegue usa tarfile de Python con rechazo de enlaces/rutas externas y un paquete propio con huella | No exponer dev servers ni aceptar paquetes/entradas no confiables. Actualizar y reevaluar la cadena completa en entorno independiente; los avisos no se ignoran para una salida productiva |

No se usó npm audit fix ni force. Para eliminar avisos: revisar changelog de cada actualización, aislar instalación de la demo, actualizar lockfiles con el gestor declarado, instalar de forma reproducible con scripts revisados y ejecutar las suites/builds afectados. Mantener la decisión de laboratorio separada de una aprobación de producción.

Responsable de seguimiento: desarrollo SaaS. Fecha de revisión: **11/12/2026 después de la demo**, o antes si se expone el servicio fuera de la LAN, se habilita SSR/dev server o cambia la política de certificados/navegación. Bloquear un piloto productivo hasta reevaluar los hallazgos y los controles de autenticación/rate limiting distribuido del roadmap.

Fuentes: [Electron/eMudhra](https://github.com/advisories/GHSA-jr5w-w6x2-84p9), [Router SSR/outlets](https://github.com/advisories/GHSA-62vg-58rm-qff7), [Router SSR/query params](https://github.com/advisories/GHSA-57xq-rjx2-v5xh), [cross-spawn Windows](https://github.com/advisories/GHSA-w3gc-668g-rf8f). Los demás enlaces individuales se conservan en los JSON de npm audit.
