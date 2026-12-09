# 01 · Acceso, sucursal y apertura/cierre de caja

**Revisión documental: 07/12/2026.** Contrastada con el código y los registros de desarrollo disponibles. La aceptación visual y el ensayo de demo los realiza el usuario; esta revisión no equivale a una prueba operativa nueva.

En el navegador, el ingreso pide el **código de empresa** además del usuario y la contraseña. Si la API corresponde a una sucursal instalada, esa sucursal se confirma automáticamente después del ingreso; en un servidor compartido todavía se elige entre las sucursales asignadas. En la caja Electron, antes de ingresar se ven **empresa, sucursal y caja** vinculadas a esa terminal; no se pide código de empresa ni se elige sucursal. Revisá esos datos antes de operar. Si aparece **Caja no vinculada**, no podrás iniciar sesión hasta que administración vincule o renueve la credencial de esa caja.

## Ingresar en la caja Electron

1. Comprobá la empresa, sucursal y caja que aparecen antes del ingreso.
2. Escribí tu usuario o correo y contraseña, y pulsá **Ingresar**. El sistema abre automáticamente la sucursal vinculada a esa caja; no hay que confirmarla ni se puede cambiar desde el POS.
3. Si aparece un aviso de falta de acceso a la sucursal, pedí a administración que revise tu asignación. Elegir otra sucursal no es una solución para esa caja.

## Ingresar desde el navegador

1. Escribí el código de empresa, usuario o correo y contraseña.
2. En una instalación vinculada a una sucursal, el sistema comprueba tu asignación y abre directamente **Administración** si tenés permiso. No aparece el selector ni **Cambiar sucursal**. En un servidor compartido, elegí una sucursal habilitada y pulsá **Confirmar sucursal**.
3. Podés usar **Cerrar sesión**. En el servidor compartido también podés usar **Cambiar sucursal** cuando tus permisos lo permitan.

El POS requiere una caja activa y una credencial de esa caja guardada en el perfil local de Electron. Que la caja figure activa en Administración no reemplaza esa credencial. Si aparece **Caja no disponible**, un administrador debe revisar o renovar la vinculación de la terminal; el cajero no debe intentar cobrar desde otra caja por su cuenta.

## Abrir la caja

El POS no permite operar tickets ni cobrar sin turno abierto. Después de ingresar con tu usuario, la pantalla de apertura muestra únicamente **Monto que queda en caja** y el botón **Abrir caja**. El importe sugerido es lo contado menos lo entregado en el último cierre de esa caja; podés modificarlo antes de abrir. Si no hay un cierre con arqueo, aparece $0. La cabecera mostrará la sucursal, caja, cajero y los botones **Cierre de caja** y **Retiro de efectivo**.

El turno atribuye ventas, cobros y movimientos al cajero responsable de esa caja. Otras cajas de la misma sucursal pueden estar abiertas al mismo tiempo; sus turnos y tickets no se mezclan.

## Consultar y cerrar la caja

Pulsá **Cierre de caja** para ver el resumen: ventas, efectivo de esas ventas, cargos a cuenta, cobranzas de cuenta, otros medios y **efectivo registrado en caja**. Este último es un saldo contable que incluye el fondo inicial; **no es un arqueo físico**. En esa misma pantalla, antes de confirmar el cierre, podés **Imprimir resumen** o **Descargar PDF**. El documento se marca como *provisional*: consultar, imprimir o descargar no cierra el turno.

Para hacer un retiro, pulsá **Retiro de efectivo** junto a **Cierre de caja**. La ventana muestra el efectivo registrado en la caja y el importe **Disponible para retirar** del turno, actualizado al abrirla y al pulsar **Actualizar**. Si hay cobros aprobados de ventas todavía pendientes, se muestran dentro del total registrado pero se excluyen del disponible hasta confirmar esas ventas. Ingresá el importe y el motivo. La persona responsable presente selecciona su usuario e ingresa su PIN de seis dígitos en esa misma ventana. Al confirmar, la caja comprueba su permiso y el efectivo disponible, registra al autorizante y descuenta el importe inmediatamente del turno. El disponible vuelve a actualizarse después del retiro. El retiro aparece en la rendición. Un retiro pendiente creado con el flujo anterior sigue impidiendo cerrar la caja hasta que un administrador lo resuelva. El PIN se configura en **Administración → Usuarios → Configurar PIN de retiros** para un usuario con permiso de aprobar retiros.

Antes de pulsar **Cerrar caja**, confirmá o cancelá todos los tickets A–D pendientes y resolvé los cobros o retiros pendientes. El sistema bloquea el cierre mientras exista cualquiera de esas condiciones. Ingresá el efectivo contado y el efectivo entregado; al confirmar, la pantalla muestra la rendición final con ventas, cobranzas, retiros y diferencia. También podés imprimir o descargar ese informe definitivo antes de salir. La impresión y el PDF son documentos internos no fiscales; si falla la impresión, el cierre sigue registrado y podés reintentar. El siguiente responsable debe identificarse con su propio usuario y abrir un turno nuevo; no debe continuar con la sesión del cajero anterior.

### Qué representan los dos importes del cierre

- **Efectivo contado al cierre:** el dinero físico que encontrás en el cajón. Se compara con el efectivo registrado del turno para calcular la diferencia.
- **Efectivo entregado:** la parte del dinero contado que entregás al responsable al cerrar. Lo contado menos lo entregado se sugiere como fondo inicial del turno siguiente de esa misma caja; el nuevo cajero puede editarlo.

Ejemplo didáctico: si el saldo registrado es $6.000, contás $6.000 y entregás $5.000, la diferencia es $0 y quedan $1.000 como fondo sugerido. Un retiro ya aprobado figura descontado en el saldo del turno: no lo sumes nuevamente como efectivo entregado. Estos importes son un ejemplo, no una consulta del saldo actual.

## Si no aparece la sucursal o la caja

- Si el navegador no muestra sucursales disponibles o no ingresa a la sucursal instalada, pedí al administrador que revise tus asignaciones y el estado de esa sucursal. No elijas otra para eludir el problema.
- Si Electron informa que tu usuario no tiene acceso a la sucursal de esa caja, pedí al administrador que te asigne a ella.
- Si la caja está inactiva o su credencial local falta/caducó, pedí al administrador que la reactive o rote la credencial y la vincule al perfil de Electron correspondiente.
- Si un turno ajeno sigue abierto en la caja, primero debe resolverse el relevo de responsabilidad; no compartas la sesión ni crees ventas atribuidas a otra persona.

Más detalle técnico: [acceso y cajas](../../SPEC-platform-access.md) y [cierre de venta/turno](../../SPEC-pos-checkout.md).
