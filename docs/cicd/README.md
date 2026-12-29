# Pipeline CI/CD de IncidentFlow

Archivo: `.github/workflows/ci-cd.yml` (GitHub Actions). Acción compartida: `.github/actions/prepare-env`.

## Cuándo se ejecuta
- En cada `push` a `main`, `develop` y ramas `feature/**`.
- En cada Pull Request hacia `main` o `develop`.
- Manualmente: pestaña **Actions → CI/CD IncidentFlow → Run workflow**.

## Etapas del enunciado y dónde se cumplen
| # | Etapa mínima | Trabajo | Qué hace |
|---|---|---|---|
| 1 | Obtener el código | `quality` | `actions/checkout` |
| 2 | Instalar dependencias | `quality` | `dotnet restore` y `npm ci`/`npm install` (si existen backend y frontend) |
| 3 | Análisis estático | `quality` | ShellCheck (scripts), Hadolint (Dockerfile), compilación .NET, `dotnet format` y lint del frontend |
| 4 | Pruebas automatizadas | `tests` | `scripts/test.sh --unit` (xUnit, con cobertura) y `scripts/test.sh --smoke` (contenedores) |
| 5 | Construir la imagen Docker | `build` | `docker compose build` con el ambiente PROD |
| 6 | Validar Docker Compose | `build` | `docker compose config -q` para DEV, TEST y PROD |
| 7 | Desplegar en demostración | `deploy-demo` | `scripts/run.sh prod` en un ambiente protegido `demo` |
| 8 | Verificar el funcionamiento | `deploy-demo` | `/health` y página principal con 200; fallo controlado y recuperación |
| 9 | Reporte de ejecución | `report` | `reporte-ejecucion.md` en el resumen de la ejecución y como artefacto |

## Despliegue controlado
El trabajo `deploy-demo` usa el ambiente `demo`. Para exigir aprobación manual antes del despliegue:
**Settings → Environments → demo → Required reviewers** y agregar a un integrante. El enunciado acepta entrega continua con despliegue final controlado.

## Dónde ver los resultados
- Pestaña **Actions**, la ejecución, y el resumen al final de la página con las tablas de resultados.
- **Artifacts** al final de la ejecución: `reports-tests`, `reports-build`, `reports-deploy` y `reporte-ejecucion`.

## Fuente de la aplicación
Mientras no exista código real (`.csproj` en `backend/` y `package.json` en `frontend/`), el pipeline usa el esqueleto de `skeleton/`. Cuando existan, usa el código real sin cambios en el workflow.

## Equivalente local
```bash
bash scripts/setup.sh
bash scripts/test.sh          # pruebas unitarias + humo
bash scripts/run.sh prod      # despliegue de demostración
```
