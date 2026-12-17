# La Rústica en SaaS — migración del 17/12/2026

Estado: completada en feature/ArquitecturaNubeSASS. Main y la base Windows permanecen intactas. Origen sin nuevas ventas durante la copia, según confirmación del usuario. La validación de ventanas/periféricos queda al usuario.

## Acceso y operación

- Portal: https://10.10.0.7:18444/empresas/RUSTICA/ ; empresa RUSTICA.
- Usuarios originales conservan sus contraseñas. Nuevo administrador adicional: saas-admin. Contraseña en archivo privado local, nunca en Git.
- Archivo privado: .local-backups/migration-rustica-20261217/accesos-rustica-saas.txt dentro del checkout de feature.
- Lanzador: node tools/Start-RusticaSaas.cjs a (también b, c o --check), desde el checkout de feature. Perfiles separados caja-rustica-saas-a/b/c; certificados y credenciales por entorno, sin reutilizar Torito ni main.
- Alta Cordoba: Caja A, Caja B y Caja C conservadas. Credenciales de terminal nuevas exclusivamente en destino; usuarios, turnos e historial preservados. No cerrar turnos históricos ni resetear claves por esta migración.
- Clover trasladado de Torito a Caja A de La Rústica por autorización explícita. Consulta de conexión al proveedor verificada, sin cobros. El usuario confirmó Alternate Launch Path /tenants/RUSTICA/clover/launch; Site URL https://clover-sandbox.rinformaticos.com.ar.
- Operar ahora en RUSTICA SaaS. No alternar nuevas ventas con la base local: esta copia no implementa sincronización bidireccional entre ambos entornos.

## Identidad y alcance

| Dato | Origen | Destino |
| --- | --- | --- |
| Empresa | 102ee262-53e1-48ed-9756-7c2c84bccb44 | c5a8acbc-e588-4d7e-852e-c1e0f77737a8 |
| Tenant | local | 1f0110e1-d42a-4e50-a009-da48ecaea726 |
| CUIT | 30710106513 | 30710106513 |
| Base | carnicerias_test_visual, Windows55433 | carnicerias_t_1f0110e1d42a4e50a009da48ecaea726, Linux |
| Esquema | 20261207210306_AllowPieceSaleReturnEvents | 20261217003940_AddCloverQrMode |

Sólo se importó La Rústica. Otras tres empresas locales excluidas. El respaldo completo de origen sí las contiene, permanece privado y no se usó como restauración indiscriminada.

Exportación: 80 tablas y 2340 filas, incluidos 123 productos, 211 códigos, 25 clientes, 61 ventas, 31 comprobantes fiscales, 3 devoluciones, 32 turnos y 100 movimientos de caja. Catálogos, precios, IVA, stock, reservas, cuentas corrientes, permisos, presentación/logos y configuración de periféricos copiados. Se conserva el comportamiento predeterminado Vacuna.

La empresa origen se remapea al UUID del tenant aprovisionado; identidades de sucursales, cajas y operaciones se conservan. Se agregan el administrador saas-admin y permisos nuevos del esquema actual. El actor global de auditoría se conserva inactivo y limitado al tenant, sin privilegios de fabricante. No se copian sesiones ni intentos OAuth transitorios. Conexiones centrales antiguas quedan inactivas. Credenciales ARCA, padrón y Mercado Pago reprotegidas con claves propias de RUSTICA; Clover se trasladó por separado porque no existía en la base local.

Torito se conserva con CUIT ficticio 20999999991 e integraciones deshabilitadas, también Mercado Pago. Sin asignación del Clover físico. Historial propio conservado; PILOTO sin cambios. No se convierte ARCA de homologación en producción ni se habilita QR Fiserv.

## Procedimiento y garantías

1. Respaldo local pg_dump formato custom, catálogo pg_restore --list correcto, fuente leída en transacción READ ONLY.
2. Exportación selectiva con tabla/propietario explícito y rechazo de tablas desconocidas; secretos sólo dentro de sobre RSA-OAEP/AES-GCM.
3. Respaldo de Torito/control y recursos privados antes del cambio de identidad. Aprovisionador crea la nueva base con owner/runtime propios.
4. Destino no disponible mientras se importa en transacción única. Guardia de base nueva, sin ventas previas ni sucursales; marcador impide reimportación. Desactivación temporal de triggers limitada al destino nuevo, seguida de validación explícita de todas las claves foráneas.
5. Comparación de cada fila importada y todas sus columnas de origen por tipos/clave primaria. Reprotección y descifrado de credenciales comprobados.
6. Clover: primero se retira y verifica la asignación en Torito, después se inserta destino. Ante fallo sólo se restaura origen si rollback y ausencia en destino quedan confirmados; incertidumbre deja origen sin asignación.
7. Credenciales nuevas de las tres cajas durante la ventana de migración, publicación RUSTICA ready y pruebas por HTTPS con CA verificada.

Herramientas de una migración específica, con guardas de identidad/ruta; no son un importador genérico ni deben repetirse sobre una empresa en uso:

- tools/Carnicerias.Bootstrap/CompanyMigrationCommand*.cs y comandos export-company-saas, import-company-saas, move-clover-saas.
- deploy/cloud-dev/migrate-rustica.py: preparación, aprovisionamiento y estado.
- deploy/cloud-dev/rustica/import.py, move-clover.py, publish.py: fases sensibles, una sola vez.
- deploy/cloud-dev/rustica/final-backup.py: respaldo privado del destino y sus recursos, después de comprobar conexión.
- deploy/cloud-dev/rustica/verify-totals.py: comparación financiera de sólo lectura origen/destino.
- deploy/cloud-dev/rustica/verify-http.py: ingreso, estructura, catálogo, configuración, historial, copias y consulta de conexión. No emite comprobantes ni cobra; puede renovar OAuth de Clover, por eso el respaldo final se tomó después.

## Evidencias y límites

333 pruebas C# correctas; Bootstrap/API compilan y publican. Comparación exacta de filas y relaciones aprobada; totales independientes de ventas, comprobantes, devoluciones, caja, deudas/cobranzas y stock/reservas coinciden. Verificadas las credenciales de A/B/C, portal, ingreso administrador, catálogo, cuentas e historial; Torito y PILOTO ready. HTML y PDF de una factura y una NC con detalle completo responden correctamente. Cero ventas, comprobantes, cobros o reintegros creados por estas pruebas. Validación visual del cliente y pruebas físicas de cobro/periféricos pendientes del usuario.

**Limitación previa conservada:** 10 de los 27 comprobantes autorizados del origen carecen de snapshot fiscal. Los 31 registros, 27 CAE, 20 snapshots totales y 30 líneas de IVA se copiaron como estaban. Esos 10 no pueden reimprimirse con el constructor actual (RECEIPT_FISCAL_DATA_INCOMPLETE). Recuperar datos verificables en una tarea posterior; no inventar impuestos/detalles, no reemitir. La migración no perdió ese detalle: ya faltaba en Windows.

## Respaldos y reversión

- Windows: .local-backups/migration-rustica-20261217/source-before-migration.dump, manifiesto y sobre cifrado; ACL privada usuario/SYSTEM.
- Linux: backups previos registrados en migration-rustica-20261217/migration.json. Final después de verificar OAuth: /home/usuario/carnicerias-saas-dev/backups/rustica-final-20261217T150725Z.
- Respaldo final contiene dump y recursos privados del tenant, claves de protección, conexiones/credenciales de aprovisionador y terminales. Modo0700/0600, sin secretos en repositorio.
- Catálogo de restauración verificado; no se hizo ensayo de restauración porque requeriría otra base no autorizada.
- Antes de volver al local: detener nuevas operaciones SaaS y conciliar todo lo registrado desde el corte. No ejecutar ambos ambientes con las mismas integraciones. La fuente intacta permite reversión del corte original; después de nuevas ventas se requiere plan de conciliación y respaldo actualizado.
- Antes de restaurar un respaldo con tokens Clover, verificar su vigencia: una renovación OAuth posterior puede invalidar refresh tokens antiguos. Retirar asignación física del entorno saliente antes de habilitar otro.

Release desplegada: f40be138a611f0236558bc09d54518fdc09babc773d6ce77a1ff873758dff36f, API/Bootstrap f40be138a611. Bridge Clover existente sin cambios. Servicios Linux ajenos y main protegidos.
