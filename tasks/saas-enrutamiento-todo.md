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

- [ ] R1.1 Contrato de rutas y contexto: pruebas RED/GREEN.
- [ ] R1.2 Registro de recursos autorizado, resolución y recursos por request.
- [ ] R1.3 Integración API, cookies y comprobaciones fiscales.
- [ ] R1.4 Tests, publicación Linux, regresión Torito, documentación y horas.

## Abusos que deben rechazarse

Ruta desconocida, codificación no canónica, recurso no autorizado, referencias/identidad distintas, reutilización de contexto, cookie de otra ruta, credencial de otra empresa, conexión duplicada entre recursos, inyección de conexión por header; indisponibilidad sin fallback. No se declara prueba con dos bases hasta ejecutarla con autorización específica.
