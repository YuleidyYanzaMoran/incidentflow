# Ambientes de IncidentFlow

Los tres ambientes usan los mismos Dockerfile y el mismo `compose.yaml` base. Cada uno añade un archivo `compose.<ambiente>.yaml` y su propio `.env.<ambiente>`.

## Diferencias entre ambientes

| Aspecto | DEV | TEST | PROD / Demo |
|---|---|---|---|
| Propósito | Desarrollo y depuración | Pruebas automatizadas y verificación en CI | Versión final para la defensa |
| Comando | `./scripts/run.sh dev` | `./scripts/run.sh test` | `./scripts/run.sh prod` |
| Archivos Compose | `compose.yaml` + `compose.dev.yaml` | `compose.yaml` + `compose.test.yaml` | `compose.yaml` + `compose.prod.yaml` |
| Variables | `.env.dev` | `.env.test` | `.env.prod` |
| Puerto HTTPS (host) | 8443 | 9443 | 443 |
| Puerto HTTP (redirige a HTTPS) | 8080 | 9080 | 80 |
| `ASPNETCORE_ENVIRONMENT` | Development | Testing | Production |
| Nivel de logs | Debug | Information | Information |
| Base de datos | Volumen persistente; puerto local 15432 abierto para depuración | Efímera (tmpfs): se recrea limpia cada vez | Volumen persistente; sin puerto expuesto |
| Reinicio automático | No | No | Sí (`unless-stopped`) |
| Nombre del proyecto Compose | `incidentflow-dev` | `incidentflow-test` | `incidentflow-prod` |

Dentro de la red de contenedores, Nginx escucha siempre en el 443. Solo cambia el puerto publicado en el equipo anfitrión, de modo que DEV, TEST y PROD pueden coexistir.

## Puesta en marcha

```bash
./scripts/setup.sh          # dependencias, .env.* con secretos aleatorios y certificado HTTPS
./scripts/run.sh dev        # levanta DEV y espera a /health
./scripts/run.sh dev --status
./scripts/run.sh dev --logs
./scripts/run.sh dev --down           # detiene
./scripts/run.sh dev --down --clean   # detiene y borra los datos
./scripts/test.sh           # pruebas unitarias + verificación del despliegue en TEST
```

Abre `https://localhost:8443` (DEV). El navegador avisa que el certificado no es de confianza: es autofirmado y es lo esperado.

## Seguridad de la configuración
- Los archivos `.env.dev`, `.env.test`, `.env.prod` y `docker/nginx/certs/*` están en `.gitignore`. Solo se versionan las plantillas `*.example`.
- `setup.sh` genera contraseñas y secretos JWT aleatorios; no hay credenciales en el repositorio.
- En GitHub Actions los secretos se guardan en *Settings → Secrets and variables → Actions*.

## `APP_SOURCE`: qué código se ejecuta

| Valor | Backend | Frontend |
|---|---|---|
| `skeleton` | esqueleto | esqueleto |
| `backend` (valor de las plantillas) | código real | esqueleto |
| `app` | código real | código real |

Cuando exista `frontend/`, cambiar a `APP_SOURCE=app` en cada `.env.*` y en las plantillas `*.example`.

## Variables del backend

`setup.sh` no modifica un `.env.*` que ya existe. Si el tuyo es anterior al backend, copia desde la plantilla las variables que falten:

| Variable | Uso |
|---|---|
| `AUDIT_DB_NAME` | Base de auditoría. El backend la crea al arrancar |
| `RECUPERACION_SECRET` | Protege los códigos de recuperación (32 caracteres o más) |
| `SUPERADMIN_NOMBRE`, `SUPERADMIN_CORREO` | Primer superadministrador. Solo se usan si no existe ninguno. Su clave se genera al azar, llega a ese correo, caduca en 24 horas y hay que cambiarla al entrar |
| `SMTP_HOST`, `SMTP_PUERTO`, `SMTP_SEGURIDAD`, `SMTP_USUARIO`, `SMTP_CLAVE`, `SMTP_REMITENTE` | Servidor de correo. `SMTP_SEGURIDAD` es `starttls`, `ssl` o `ninguna` |

**Correo en DEV:** nada sale a Internet. Mailpit captura los mensajes y se leen en `http://localhost:8025`.
**Correo en TEST y PROD:** hay que configurar `SMTP_*`. Sin servidor de correo, nadie recibe su contraseña, tampoco el superadministrador. Si ya arrancó así, configúralo, reinicia y usa la recuperación de contraseña.

**Documentación de la API:** en DEV, `https://localhost:8443/api/docs`.

## Contrato con el backend y el frontend (para Franklin)
**Backend (.NET 11)**
- Escucha en el puerto **8080** (`ASPNETCORE_URLS` ya viene definido).
- Todas las rutas de la API cuelgan de **`/api/...`** y expone **`GET /health`** (200 si responden el backend y sus dos bases de datos).
- Lee las conexiones de `ConnectionStrings__Default` y `ConnectionStrings__Auditoria`.
- Lee JWT de `Jwt__Secret`, `Jwt__Issuer` y `Jwt__Audience`, y el nivel de logs de `Logging__LogLevel__Default`.
- `compose.yaml` indica qué proyecto publicar con el argumento `API_PROJECT`.

**Frontend (Next.js)**
- Debe funcionar con `npm run build` y `npm start`, y escuchar en el puerto **3000**.
- Debe llamar a la API con ruta relativa **`/api`** (variable `NEXT_PUBLIC_API_URL=/api`), nunca con `localhost:puerto`.

## Problemas frecuentes
| Síntoma | Causa y solución |
|---|---|
| `port is already allocated` | Otro programa usa ese puerto. Cambia `HTTPS_PORT`, `HTTP_PORT` o `MAILPIT_PORT` en el `.env.*` |
| Error al montar `docker/nginx/...` | Docker Desktop no puede leer la carpeta (a veces ocurre dentro de OneDrive). Mover el repositorio a `C:\proyectos\incidentflow` |
| `pull access denied` o etiqueta no encontrada | Revisar la etiqueta de la imagen en el Dockerfile |
| El backend no arranca: "No existe un superadministrador y faltan sus datos" | Faltan las variables `SUPERADMIN_*` en el `.env.*` |
| Nginx devuelve 502 tras reiniciar un servicio | Esperar unos segundos: el resolvedor DNS (`valid=5s`) actualiza la IP |
| Con Podman, Nginx no resuelve `backend` | Definir `DNS_RESOLVER` en el `.env.*` con la IP del DNS de la red de Podman |
