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

## `APP_SOURCE`: esqueleto o código real
Mientras Franklin no entrega la aplicación, `APP_SOURCE=skeleton` usa `skeleton/` (un backend .NET con `/health` y un frontend mínimo) para probar la infraestructura. Cuando existan `backend/` y `frontend/` reales:
1. Cambiar `APP_SOURCE=app` en cada `.env.*` (y en las plantillas `*.example`).
2. Ejecutar `./scripts/run.sh dev`.

## Contrato con el backend y el frontend (para Franklin)
**Backend (.NET 11)**
- Escucha en el puerto **8080** (`ASPNETCORE_URLS` ya viene definido).
- Todas las rutas de la API cuelgan de **`/api/...`** y expone **`GET /health`** (200 si el backend y la base de datos responden).
- Lee la conexión de `ConnectionStrings__Default` (`Configuration["ConnectionStrings:Default"]`).
- Lee JWT de `Jwt__Secret`, `Jwt__Issuer` y `Jwt__Audience`, y el nivel de logs de `Logging__LogLevel__Default`.
- La carpeta `backend/` debe contener un `.csproj` de API; el Dockerfile publica el primero que no sea de pruebas.

**Frontend (Next.js)**
- Debe funcionar con `npm run build` y `npm start`, y escuchar en el puerto **3000**.
- Debe llamar a la API con ruta relativa **`/api`** (variable `NEXT_PUBLIC_API_URL=/api`), nunca con `localhost:puerto`.

## Problemas frecuentes
| Síntoma | Causa y solución |
|---|---|
| `port is already allocated` | Otro programa usa ese puerto. Cambia `HTTPS_PORT` en el `.env.*` |
| Error al montar `docker/nginx/...` | Docker Desktop no puede leer la carpeta (a veces ocurre dentro de OneDrive). Mover el repositorio a `C:\proyectos\incidentflow` |
| `pull access denied` o etiqueta no encontrada | Revisar la etiqueta de la imagen en el Dockerfile |
| Nginx devuelve 502 tras reiniciar un servicio | Esperar unos segundos: el resolvedor DNS (`valid=5s`) actualiza la IP |
| Con Podman, Nginx no resuelve `backend` | Definir `DNS_RESOLVER` en el `.env.*` con la IP del DNS de la red de Podman |
