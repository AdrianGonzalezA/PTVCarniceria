# Continuidad offline SaaS — próximos incrementos

16/12/2026. Estado: pendiente de implementación. Rama feature/ArquitecturaNubeSASS. Se retoma después de actualizar servidor e instalador con las mejoras de la demo. Este checklist ejecuta el roadmap existente; no habilita ventas desconectadas por sí mismo.

## Orden de trabajo

- [ ] O1 Estado de conectividad visible: distinguir servidor inaccesible, sesión vencida, credencial revocada y proveedor externo caído. La caída de ARCA no debe marcar caída del SaaS. Pruebas con transporte falso, sin cortar servicios compartidos.
- [ ] O2 Snapshot local coherente y cifrado del catálogo/precios/impuestos por empresa/sucursal/caja. Identidad y versión verificadas, escritura atómica, límite de tamaño, rechazo de datos truncados/corruptos o de otra empresa. Primer corte sólo consulta y recuperación de borrador; no confirma cobros offline.
- [ ] O3 Journal durable local: secuencia por instalación/época, ID estable y hash de contenido; fsync antes de confirmar guardado. Probar cierre forzado, disco lleno, dos solicitudes concurrentes y reinicio. Nunca reutilizar un ID para otra operación.
- [ ] O4 Recepción cloud idempotente: misma identidad y contenido devuelve el acuse original; ID repetido con contenido distinto genera conflicto. No duplicar venta, stock ni deuda. Prueba de acuse perdido y reenvío, dos empresas/cajas y orden alterado.
- [ ] O5 Habilitar operación desconectada bajo política explícita: límites configurables, vigencia de autorización local, efectivo inicialmente, stock provisional y conciliación visible. No declarar autorización ARCA ni cobro MP/tarjeta sin confirmación real. Aplicar las decisiones del PO y el camino fiscal antes de habilitar la emisión comercial.
- [ ] O6 Retorno a nube y conciliación entre dos cajas: diferencias auditables, bandeja de tareas, sin frenar nuevas ventas por validaciones externas pendientes. Pruebas de reinicio con cola y recuperación desde respaldo.

## Criterios transversales

La aceptación incluye reiniciar la caja durante un corte y demostrar que una operación reconocida como guardada no desaparece ni se ejecuta dos veces. En caso de corrupción se bloquea la cola afectada y se muestra recuperación; no se descarta silenciosamente. La eliminación/reinstalación de perfiles con pendientes requiere un procedimiento explícito. Ningún incremento crea bases nuevas ni modifica La Rústica; pruebas con archivos temporales y dobles, y luego Torito/PILOTO ya autorizados.

El prototipo no sustituye contingencia fiscal legal ni permite simular autorizaciones de proveedores. Antes de un piloto productivo: cerrar hallazgos de dependencias, restauración ensayada, firma/TLS, objetivos de recuperación y controles de soporte.

[Roadmap y decisiones](../documentacion/arquitectura/roadmap-saas-nube-y-continuidad.md). [Instalador actual](../documentacion/despliegue/pos-saas-instalador-activacion.md).
