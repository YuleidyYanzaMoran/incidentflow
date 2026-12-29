# IncidentFlow

Plataforma web de gestión de incidencias tecnológicas para TechSolutions: permite registrar, asignar, actualizar y dar seguimiento a incidencias, con historial de cambios e indicadores. Proyecto integrador de **DevOps** y **Verificación y Validación de Software** (8.º nivel, Ingeniería de Software).

## Equipo
| Integrante | Responsabilidad | Rol Scrum |
|---|---|---|
| Yuleidy | DevOps e infraestructura: ambientes, scripts, Docker, CI/CD, monitoreo | Scrum Master |
| Franklin | Aplicación: frontend, backend, API REST, base de datos, autenticación | Developer |
| Marco | Pruebas unitarias, de integración y orientadas a objetos; cobertura | Developer |
| Katherine | Plan de pruebas, matriz de casos, rendimiento (JMeter) y defectos | Product Owner |

## Arquitectura
Nginx (HTTPS, único punto de entrada) → frontend **Next.js** y backend **.NET 11** (API REST) → **PostgreSQL** (base operacional y base de auditoría). Todo se ejecuta con Docker Compose. Detalle en [docs/arquitectura/arquitectura.md](docs/arquitectura/arquitectura.md).

## Requisitos
- **Docker** con **Docker Compose** (en Windows: Docker Desktop con WSL2).
- Git, `curl`, `openssl` y un terminal Bash (Git Bash, MSYS2, WSL o Linux).
- Opcional, para pruebas locales: SDK de .NET 11 y Node.js 24.

## Inicio rápido
```bash
git clone https://github.com/YuleidyYanzaMoran/incidentflow.git
cd incidentflow
./scripts/setup.sh        # verifica dependencias, crea .env.* con secretos aleatorios y el certificado HTTPS
```
Antes de iniciar, edita `.env.dev` (archivo local, no se sube a Git):
- `SUPERADMIN_CORREO`: un correo real que controles; ahí llegará la clave temporal del superadministrador.
- `SMTP_HOST`, `SMTP_PUERTO`, `SMTP_SEGURIDAD`, `SMTP_USUARIO`, `SMTP_CLAVE` y `SMTP_REMITENTE`: datos de un servidor de correo real (por ejemplo, una cuenta de Gmail con contraseña de aplicación). Si defines `SMTP_HOST`, `SMTP_REMITENTE` es obligatorio.

```bash
./scripts/run.sh dev      # construye, levanta los servicios y espera a que /health responda
```
Abre **https://localhost:8443**. El certificado es autofirmado: el navegador mostrará una advertencia, es lo esperado. Inicia sesión con el correo del superadministrador y la clave temporal recibida; el sistema pedirá cambiarla.

| URL | Qué es |
|---|---|
| `https://localhost:8443` | Aplicación (DEV) |
| `https://localhost:8443/health` | Estado del backend y de sus dos bases de datos |

## Ambientes
| | DEV | TEST | PROD / demostración |
|---|---|---|---|
| Comando | `./scripts/run.sh dev` | `./scripts/run.sh test` | `./scripts/run.sh prod` |
| HTTPS | 8443 | 9443 | 443 |
| Base de datos | Volumen persistente | Efímera | Volumen persistente |
| Archivo de variables | `.env.dev` | `.env.test` | `.env.prod` |

Diferencias y variables en [docs/ambientes/README.md](docs/ambientes/README.md). Las plantillas son `.env.*.example`; los `.env.*` reales y los certificados **nunca** se suben a Git.

## Scripts
| Script | Para qué | Ayuda |
|---|---|---|
| `scripts/setup.sh` | Verifica dependencias, crea `.env.*` y el certificado | `--help` |
| `scripts/run.sh [dev\|test\|prod]` | Inicia, detiene (`--down`), consulta (`--status`) o muestra logs (`--logs`) | `--help` |
| `scripts/test.sh` | Pruebas unitarias (`--unit`) y verificación del despliegue en TEST (`--smoke`) | `--help` |
| `scripts/monitor.sh` | Estado y métricas (`--snapshot`) y fallo controlado con recuperación (`--failure`) | `--help` |

Todos devuelven códigos de salida: `0` correcto, `1` fallo y `2` configuración o uso incorrecto.

## Pruebas
```bash
./scripts/test.sh            # unitarias + integración (xUnit, Testcontainers) y verificación en TEST
```
Los proyectos están en `tests/` (`unit`, `integration`, `oo`) y la documentación de V&V en `docs/vv/` (plan, matriz de casos, defectos, resultados y plan de JMeter). Guía de integración: [docs/pruebas/README.md](docs/pruebas/README.md).

## CI/CD
El workflow [.github/workflows/ci-cd.yml](.github/workflows/ci-cd.yml) ejecuta las 9 etapas del enunciado: código, dependencias, análisis estático, pruebas, imágenes Docker, validación de Compose, despliegue en demostración, verificación y reporte. Los Pull Requests ejecutan las etapas 1 a 6; el despliegue pasa por el ambiente protegido `demo` (aprobación manual). Detalle en [docs/cicd/README.md](docs/cicd/README.md).

## Monitoreo
`GET /health`, logs de Nginx y backend, métricas básicas y prueba de fallo controlado con recuperación: [docs/monitoreo/README.md](docs/monitoreo/README.md).

## Estructura
```
backend/     API REST .NET 11 (Domain, Application, Infrastructure, Api)
frontend/    Interfaz Next.js
tests/       unit, integration, oo y performance (JMeter)
scripts/     setup.sh, run.sh, test.sh, monitor.sh y utilidades
docker/      Dockerfile del backend y del frontend, configuración de Nginx
.github/     Workflow CI/CD y plantillas de issues
docs/        Scrum, arquitectura, ambientes, CI/CD, monitoreo, V&V y evidencias
```

## Solución de problemas
| Síntoma | Solución |
|---|---|
| `port is already allocated` | Otro programa usa el puerto: cambia `HTTPS_PORT`, `HTTP_PORT` o `DB_HOST_PORT` en `.env.dev` |
| El backend no inicia | `./scripts/run.sh dev --logs`; revisa que existan `SUPERADMIN_CORREO` y, si usas SMTP, `SMTP_REMITENTE` |
| No llega la clave del superadministrador | Revisa spam y la configuración `SMTP_*`; ver [docs/ambientes/README.md](docs/ambientes/README.md) |
| Error al montar archivos de `docker/nginx` | En Windows, no uses una carpeta sincronizada con OneDrive: mueve el repositorio a `C:\proyectos\incidentflow` |

## Documentación
- Scrum: [Product Goal](docs/scrum/01-product-goal.md) · [Roles](docs/scrum/02-roles-y-reglas.md) · [Backlog](docs/scrum/03-product-backlog.md) · [Sprints](docs/scrum/04-sprints.md)
- [Flujo de trabajo Git](CONTRIBUTING.md) · [Entregables DevOps](docs/entregables-devops.md)
