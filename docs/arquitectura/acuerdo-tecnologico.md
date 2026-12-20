# Acuerdo tecnológico (Yuleidy y Franklin)

Acordado entre Yuleidy y Franklin. Los puntos marcados con ⚠ siguen pendientes de confirmar.

| Elemento | Decisión | Justificación |
|---|---|---|
| Backend | .NET 11 (ASP.NET Core Web API, C# 15). Versión STS publicada el 10 de noviembre de 2026, con soporte hasta noviembre de 2028 | Tipado fuerte y orientado a objetos: facilita las pruebas OO (clases `Incidencia`, `Usuario`, `GestorIncidencias`). `HealthChecks` integrado para `/health`. |
| Frontend | Next.js (React) | Interfaz web moderna que consume la API REST. Se ejecuta en su propio contenedor. |
| Base de datos | PostgreSQL | Persistencia relacional en contenedor con volumen. El backend lee la cadena de conexión desde variables de entorno (sin credenciales en el repositorio). |
| Proxy | Nginx como proxy inverso interno | Punto único de entrada HTTPS; enruta `/` al frontend y `/api` al backend. |
| Contenedores | Podman ⚠, con Dockerfile y `compose.yaml` estándar (compatibles con Docker) | Decisión del equipo. El enunciado y la rúbrica mencionan Docker y Docker Compose; se mantiene compatibilidad con ambos. |
| Protocolo y puerto | HTTPS en el puerto 443 | Todo el tráfico externo cifrado. En DEV/TEST se usan certificados autofirmados. |
| Servicios en Compose | `nginx`, `frontend`, `backend`, `db` | Cumple "al menos dos servicios de aplicación diferenciados y persistencia". |
| Puertos internos | frontend 3000, backend 8080, db 5432 (sin publicar al exterior) | Solo Nginx expone puertos. |
| Autenticación | JWT, con contraseñas almacenadas con hash Argon2id (RNF03) | Hash moderno y resistente a ataques por GPU. Se implementa con una librería NuGet de Argon2id, porque ASP.NET Identity usa PBKDF2 por defecto. |
| Pruebas | xUnit y Moq (Marco), JMeter (Katherine) ⚠ | Estándar en .NET. Cobertura con coverlet. |
| Análisis estático (CI) | `dotnet format` / analizadores y ESLint ⚠ | Etapa 3 del pipeline. |
| Estructura de carpetas | `backend/`, `frontend/`, `database/`, `docker/`, `tests/{unit,integration,system,oo}`, `scripts/`, `.github/workflows/ci-cd.yml` | Según el reparto del equipo. |
