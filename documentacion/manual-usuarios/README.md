# Base del manual de usuarios de Carnicerías

Esta carpeta reúne los procedimientos del producto. **Revisión documental del 07/12/2026:** se corrigieron diferencias de caja, balanza/QR, usuarios, recepción, transferencias y dispositivos contrastando el código y los registros de noviembre. La validación operativa de la demo sigue pendiente del usuario. Es una base de trabajo para redactar el manual definitivo, no una certificación de aptitud productiva. Los ejemplos de la instalación actual usan datos ficticios; ARCA está en homologación y Mercado Pago usa credenciales de prueba.

Para preparar la presentación del 11/12/2026, usar [la guía de demo](../producto/demo-cliente-2026-12-11.md). La clasificación de documentos vigentes e históricos está en [el índice general](../README.md).

## Recorrido de lectura

| Necesidad | Documento |
| --- | --- |
| Ingresar, identificar la sucursal de la caja y abrir/cerrar la caja | [01 · Acceso y caja](01-acceso-y-turnos.md) |
| Armar tickets, usar lector/balanza y controlar stock | [02 · Venta en el POS](02-venta-en-el-pos.md) |
| Cobrar, emitir comprobantes de prueba y cobrar cuentas | [03 · Cobros y comprobantes](03-cobros-y-comprobantes.md) |
| Consultar ventas, cuentas e inventario desde administración | [04 · Negocio](04-negocio.md) |
| Mantener maestros, usuarios e integraciones | [05 · Configuración](05-configuracion.md) |
| Consultar el negocio de varias sucursales desde la central | [06 · Administración central](06-administracion-central.md) |
| Crear empresas y administradores centrales | [07 · SuperAdmin central](07-superadmin-central.md) |
| Interpretar mensajes y conocer límites del corte | [Límites y problemas frecuentes](06-limites-y-problemas-frecuentes.md) |

## Perfiles y entornos

- **Cajero:** vende desde una caja identificada en Electron y abre su propio turno. No debe compartir su usuario con el siguiente responsable.
- **Administrador:** trabaja en **Negocio** y **Configuración** con los permisos asignados. La administración puede abrirse en navegador cuando la interfaz web esté servida; el POS se revisa y opera en Electron.
- **Administrador central de empresa:** consulta únicamente las sucursales registradas de su empresa en el portal central; no hereda permisos de una instalación POS.
- **SuperAdmin central:** crea empresas centrales y sus administradores desde `/superadmin`, con una cuenta propia del portal central.
- Las opciones visibles dependen de los permisos de la sesión. Una sucursal puede tener varias cajas, y cada caja conserva sus propios turnos y tickets A–D. El stock pertenece a la sucursal y es compartido.

## Criterio editorial para el manual definitivo

Se documenta la operación observable en pantalla. Los contratos técnicos y las decisiones futuras siguen en los archivos `SPEC-*` del repositorio; no se mezclan con instrucciones para cajeros. Antes de publicar un manual de producción faltará sustituir los ejemplos ficticios, validar reglas fiscales con el responsable contable, incorporar capturas hechas en Electron para el POS y revisar cada procedimiento con usuarios de caja y administración. No agregar usuarios, contraseñas, tokens, certificados ni credenciales de terminal a esta carpeta.
