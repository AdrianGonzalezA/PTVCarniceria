# Base SaaS de desarrollo — 10/12/2026

Estado: desplegada y verificada en `feature/ArquitecturaNubeSASS`. Es el primer paso de infraestructura de P1; la API cloud, el aprovisionamiento de tenants y la operación offline siguen pendientes.

## Decisión y aislamiento

El usuario autorizó expresamente una base nueva en Docker del Linux, conservando la base actual de la demo. Se eligió una instancia independiente porque el servidor aloja otros proyectos y no corresponde compartir sus usuarios, bases ni volúmenes.

| Recurso | Valor |
| --- | --- |
| Host / SSH | RI-VM, `usuario@10.10.0.7:22` |
| Directorio privado | `/home/usuario/carnicerias-saas-dev` |
| Proyecto / contenedor | `carnicerias-saas-dev` / `carnicerias-saas-dev-db` |
| Base vacía | `carnicerias_saas_dev` |
| Usuario propietario / migraciones | `carnicerias_saas_owner`; sin superusuario, creación de bases ni roles |
| Volumen / red propios | `carnicerias-saas-dev-pgdata` / `carnicerias-saas-dev-net` |
| Acceso SQL | Sólo `127.0.0.1:55434` del Linux; no publicado en la LAN |
| Motor | PostgreSQL 18.7 bookworm, imagen fijada por digest en Compose |
| Límites | 512 MiB, sin swap adicional, 0,5 CPU, 128 procesos, 30 conexiones |
| Secretos | Generados en el Linux, `.secrets/postgres_password` y `.secrets/owner_password`; fuera de Git |
| Evidencia remota | `before-containers.json` y `verification.json` en el directorio privado |

La base de la demo sigue siendo `carnicerias_test_visual`, puerto **55433 del Windows**. Ningún perfil o cadena de conexión local se cambió. No se copiaron datos de La Rústica ni se ejecutaron migraciones de negocio.

El host es compartido: 2 CPU y aproximadamente 5,8 GiB de RAM. El límite elegido acota este laboratorio; no es dimensionamiento para producción. No ejecutar builds pesados ni ampliar recursos durante la preparación de la demo.

## Operación

Los archivos de esta carpeta se despliegan en el directorio indicado mediante SSH. `bootstrap.py` debe ejecutarse allí con Python 3 y el usuario `usuario` con acceso a Docker:

```sh
cd /home/usuario/carnicerias-saas-dev
python3 bootstrap.py
docker compose ps
```

El script verifica host/IP, propiedad del directorio y etiquetas de recursos. En la primera ejecución genera contraseñas distintas; en las siguientes las conserva y no recrea una base existente. Si falta un secreto de un volumen existente, se detiene: recuperarlo, no regenerarlo. La marca `.project` pertenece al laboratorio; no usarla para adoptar recursos ajenos.

`init/10-owner.sh` sólo se ejecuta con un volumen vacío. No sirve como migración. Ante una inicialización fallida, revisar sólo este proyecto y recuperar el estado; no borrar volúmenes para reintentar automáticamente.

Las contraseñas quedan en archivos 0444 dentro de un directorio 0700: el proceso PostgreSQL puede leer los montajes, y otros usuarios del host no pueden atravesar el directorio. Docker/root y el usuario propietario mantienen acceso privilegiado. No imprimir secretos en logs ni copiarlos a Git.

Para acceso desde Windows, abrir un túnel explícito; no está abierto permanentemente:

```powershell
ssh -i "$env:USERPROFILE\.ssh\vera_ri_vm" -o IdentitiesOnly=yes -o StrictHostKeyChecking=yes -o ExitOnForwardFailure=yes -N -L 127.0.0.1:55434:127.0.0.1:55434 usuario@10.10.0.7
```

Usar luego host local 127.0.0.1, puerto 55434, base y rol de la tabla, con la contraseña de propietario conservada en el servidor. El puerto local debe estar libre. Cerrar el túnel al terminar. No reutilizar el perfil ni los secretos de la demo. La futura API necesitará un rol de ejecución con permisos de negocio limitados, distinto del propietario de migraciones.

Para detener sólo el laboratorio, desde su directorio: `docker compose stop db`. Para retomarlo: `python3 bootstrap.py`. No detener Docker globalmente, no usar prune ni eliminar volúmenes. No incorporar migraciones o servicios de otros proyectos a este Compose.

## Evidencia del 10/12/2026

- Compose validado; contenedor saludable con PostgreSQL 18.7.
- Autenticación TCP correcta con el propietario; privilegios elevados desactivados.
- Base con cero tablas de usuario, sin seed ni esquema comercial.
- Base y rol persistieron al recrear exclusivamente el contenedor nuevo conservando su volumen.
- Segunda ejecución de bootstrap sin reinicio del contenedor.
- Puerto comprobado por protocolo PostgreSQL y publicado exclusivamente en loopback.
- Los 17 contenedores preexistentes conservaron ID, estado, fecha de inicio y contador de reinicios.
- Se corrigió durante la instalación una red `internal` que impedía publicar el puerto en esta versión de Docker. Se conserva una red propia de tipo bridge y la restricción de loopback.

No hay todavía respaldos automáticos, PITR, TLS para acceso SQL directo, migraciones cloud ni aplicación desplegada. Antes de guardar datos que deban conservarse, configurar y probar backup/restauración. El acceso remoto actual queda cifrado por el túnel SSH.

## Próximo paso

Preparar API y configuración cloud independientes con un rol de ejecución propio, migraciones controladas y datos ficticios nuevos. Después incorporar directorio de tenants y enrutamiento según el [roadmap SaaS](../../documentacion/arquitectura/roadmap-saas-nube-y-continuidad.md), sin apuntar jamás los prototipos a la base de la demo.

Referencias: [imagen oficial PostgreSQL y montaje de datos desde v18](https://hub.docker.com/_/postgres), [secretos de Docker Compose](https://docs.docker.com/compose/how-tos/use-secrets/).
