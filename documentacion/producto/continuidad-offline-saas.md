# Continuidad sin conexión — RI POS SaaS

16/12/2026. Primera versión de laboratorio en feature/ArquitecturaNubeSASS. Cliente Windows 0.3.0; main y La Rústica local no se modifican.

## Uso

1. Con Internet, iniciar sesión y abrir la caja. Esperar que la barra de continuidad indique disponibilidad: se prepara el catálogo y un permiso local de esa empresa, sucursal, caja, cajero y apertura.
2. Ante caída del SaaS, entrar en **Seguir vendiendo**. Buscar por nombre, código o EAN; cargar cantidades y efectivo. Sólo se ofrecen productos del catálogo preparado.
3. Guardar la venta. La confirmación aparece después de persistir el registro cifrado en disco. Se puede ver la copia local no fiscal con el formato de ticket existente.
4. Al volver la conexión, el cliente reenvía automáticamente la cola. Un reinicio conserva ventas y borrador. Revisar las operaciones que indiquen intervención; no borrar el perfil ni reinstalar para descartarlas.
5. Antes de cerrar caja, sincronizar pendientes y resolver o vaciar el borrador local. El cierre queda bloqueado mientras existan.

Es un circuito de **ventas nuevas**: un ticket iniciado en el POS habitual permanece allí; no se traspasa automáticamente una confirmación online de resultado incierto. No cobrar dos veces esa operación.

## Alcance y políticas

Primera etapa: efectivo, consumidor final, productos por unidad o peso, precios e IVA del catálogo preparado. Permite ticket no fiscal o solicitud de factura electrónica pendiente. No obtiene ni simula CAE desconectado: la copia local es no fiscal y la autorización posterior se atiende mediante el circuito ARCA existente. La caída de ARCA por sí sola no habilita el modo sin SaaS.

No incluye cobros tarjeta/QR/MP, cuenta corriente, devoluciones offline, piezas trazables ni etiquetas QR compuestas. La disponibilidad de stock es provisional: al sincronizar se registra el movimiento y puede haber déficit genérico para conciliar; stock protegido no se consume. Reapertura/conciliación administrativa de una apertura ya cerrada requiere soporte; no se mueve una venta a otra apertura silenciosamente.

Configuración de servidor: OfflineSales:Enabled, OfflineSales:Hours (1–24, laboratorio8) y OfflineSales:MaximumSale (laboratorio ARS1.000.000). Renovación cada cinco minutos entre carritos, sin cambiar precios de un carrito activo. Recepción de operaciones nuevas hasta siete días después del vencimiento del permiso, con fecha de venta dentro de su vigencia. Un acuse de una operación ya recibida puede recuperarse después sin repetirla. No hay pantalla de administración de estas políticas aún.

La balanza utiliza la asignación nativa preparada y exige lectura estable y prueba nativa cuando corresponde. El peso manual depende de permisos/configuración. Las asignaciones de dispositivos quedan disponibles localmente; no se afirma haber ensayado hardware físico en esta entrega.

## Persistencia y recuperación

Journal cifrado con safeStorage/DPAPI del usuario Windows, ligado a instalación/empresa/credencial. Escritura serializada, temporal exclusivo, fsync y reemplazo atómico antes de reconocer el guardado. IDs estables y comparación de contenido impiden reutilizar una operación para otra venta. Un marcador separado permite deshabilitar la autorización al salir incluso si el disco impide reescribir el journal grande.

El servidor valida permiso protegido por claves del tenant, identidad, rol vigente, apertura, precios e impuestos; aplica venta, efectivo y stock en una transacción. El reenvío devuelve el mismo acuse. Un ID con contenido distinto se rechaza. No se requiere conservar la cookie para enviar pendientes tras reinicio. Una revocación bloquea nuevas ventas; los registros locales se conservan.

Capacidad: 32MiB, hasta1000 pendientes y5000 registros. Corrupción, identidad distinta o errores de disco bloquean la operación sin reiniciar ni borrar la cola. Respaldar el perfil con la aplicación cerrada mediante soporte autorizado; los archivos DPAPI no constituyen una copia portable para otra PC/usuario. Destrucción del disco sin respaldo no queda resuelta por esta versión. Un reinicio offline permite continuar sólo durante la vigencia local autorizada; no habilita otro cajero sin conexión.

## Verificación realizada

298 pruebas C#,178 nativas y387 web aprobadas; ESLint de cambios web, compilaciones API/web/Electron e instalación/desinstalación0.3.0 correctas. La primera invocación web usó una opción de workers no soportada; se corrigió la invocación, sin cambiar pruebas ni umbrales.

Prueba real autorizada en Torito: caja/cajero exclusivos; dos ventas ficticias en efectivo por ARS20.176,25. Cliente Electron sin BrowserWindow, con DPAPI Windows y módulos del ASAR distribuido. Se simuló la caída sólo en ese cliente, se reinició con cola y borrador, y se perdió deliberadamente una respuesta después del commit cloud. El reenvío dejó dos ventas y aplicó stock/efectivo exactamente una vez. Apertura de prueba cerrada y cajero inactivo; las ventas permanecen como datos de prueba. Sin llamadas a ARCA ni pagos externos.

Una aserción tardía del harness de recuperación intentó leer un permiso ya podado después de sincronizar y falló; se corrigió el harness. La recuperación durable se comprobó después por otra ejecución de sólo lectura y por SQL: dos acuses, cero pendientes. También se comprobó rechazo del cajero inactivo y de credencial Torito en PILOTO. El rechazo de contenido alterado se cubre en pruebas unitarias, sin afirmar esa variante como integración real ejecutada. Evidencias privadas: offline-smoke-20261216/{local,lost-ack,verify-recovered}.json en Windows y offline-sales-verification-20261216.json / offline-final-verification-20261216.json en Linux. No versionar entradas privadas de prueba.

Pendientes para ampliar: corte simultáneo de dos cajas, conciliación administrable y resolución asistida, restauración ensayada y copias externas, contingencia fiscal acordada, actualización/firma del instalador y aceptación visual/hardware/otra PC. No se declara listo para producción.
