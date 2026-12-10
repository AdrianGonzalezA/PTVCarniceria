# Enrutamiento SaaS — R1

10/12/2026. Autorizado continuar por el usuario; feature/ArquitecturaNubeSASS, main protegida.

## Contrato

- API explícita `/tenants/{CODE}/api/...`, código canónico validado; desconocido/malformado no usa fallback. La ruta selecciona destino pero no acredita acceso.
- Directorio consultado mediante conexión de control explícita, independiente del DbContext comercial. Sólo referencias presentes en allowlist privada del operador se resuelven a conexión/keyring. Sin rutas/conexiones enviadas por cliente.
- DbContext y proveedores fiscales se ligan al tenant del request antes de resolver servicios. Contexto inmutable; falla si no está ligado. Claves Data Protection con discriminador y ubicación propios; caché WSAA aislada.
- Autenticación y autorización existentes se ejecutan contra la base elegida. Cookie HttpOnly/Secure/Strict con Path específico; sesiones, cajas y permisos se vuelven a validar.
- `/api` conserva alias fijo Torito para perfiles abiertos; no selecciona otra empresa por headers ni cuerpo. Ruta explícita no cambia de empresa por CompanyCode. No modifica perfiles o binarios de demo.
- Disponibilidad y esquema se comprueban por tenant; un fallo no redirige a otra base. Control inaccesible devuelve 503.
- Integraciones salientes obedecen tenant actual. Clover tiene callback global fijo y no está configurado en Torito: rutas Clover se rechazan en modo compartido hasta adaptar su callback, sin usar otra empresa por defecto.
- El portal y el instalador no reciben aún un selector multiempresa; este incremento es de API.
- Pruebas reales sólo sobre Torito; aislamiento entre dos recursos se prueba sin abrir nuevas bases. Segunda base/réplicas permanecen R2.

## Ejecución

- [x] R1.1 Contrato de rutas y contexto: pruebas RED/GREEN.
- [x] R1.2 Registro de recursos autorizado, resolución y recursos por request.
- [x] R1.3 Integración API, cookies y comprobaciones fiscales.
- [x] R1.4 Tests, publicación Linux, regresión Torito, documentación y horas.

## Abusos que deben rechazarse

Ruta desconocida, codificación no canónica, recurso no autorizado, referencias/identidad distintas, reutilización de contexto, cookie de otra ruta, credencial de otra empresa, conexión duplicada entre recursos, inyección de conexión por header; indisponibilidad sin fallback. No se declara prueba con dos bases hasta ejecutarla con autorización específica.

## Resultado verificado

255 pruebas C# aprobadas; publicación Linux correcta. 40 solicitudes concurrentes con dos configuraciones de DbContext sin abrir SQL, rechazo sin fallback, contexto inmutable, cookies protegidas y separación del discriminador incluso usando el mismo material de claves en prueba. La comprobación de dos bases independientes con credenciales reales corresponde a R2.

Release05 desplegada: API 6a64df4f2a81. HTTP real Torito verificó acceso raíz y explícito, login, cookies Path/HttpOnly/Secure/Strict, lectura fiscal y catálogo, cierre de sesión en ambas rutas, dos cajas limitadas a sus sucursales, código empresa distinto rechazado, cookie raíz reenviada al prefijo y cookie cifrada reenviada a raíz rechazadas, manipulación/terminal inválidos y 12 health concurrentes. Sin llamadas externas, ventas ni emisiones para validar. 17 contenedores anteriores sin cambios.

Se probó arranque real legado Development con validación de dependencias en un puerto efímero independiente y conexión ficticia nunca abierta; proceso terminado. La revisión corrigió captura de scoped desde singleton legado y comparación central/local de CUIT/esquema/referencias. El despliegue exige además health de Torito para activar recuperación, no sólo disponibilidad de control. Sin inyectar caídas a la caja en uso.

La allowlist se carga por despliegue. Fallos de un secreto no se reutilizan como conexión de otro tenant; destinos físicos duplicados quedan no disponibles. La caché DP se reutiliza por tenant; los proveedores ARCA del modo enrutado son scoped y reutilizan tickets cifrados y bloqueo de archivo persistentes. Se pierde la caché en memoria entre requests, sin renovar tickets por ese motivo; optimización posterior si las mediciones lo requieren.

Limitaciones: único tenant/base real autorizado; control comparte físicamente esa base (punto único de disponibilidad), sin pruebas de dos bases ni réplicas. No hay selector multiempresa en portal ni instalador. Callbacks Clover bloqueados; MP requiere URL canónica y cuenta/vinculación correcta por tenant, no escaneo global de bases. No habilitar otra empresa con cuentas MP compartidas sin resolver entrega de notificaciones. El aislamiento por ruta no habilita contenido activo arbitrario de tenants en el mismo origen.


## Actualización posterior: Superadmin y segundo tenant

Los límites anteriores describen el cierre de este incremento. El 10/12 se autorizó y verificó PILOTO con base independiente, alta durable desde Superadmin, micrositio propio y dos sucursales/cajas creadas por su administrador. Aislamiento real de sesiones/credenciales/CONNECT y recuperación comprobados. Ver [S1–S6](saas-superadmin-todo.md). R2 sigue abierto sólo para réplicas/balanceador, separación física del control y coordinación distribuida; offline e instalador permanecen en roadmap.
