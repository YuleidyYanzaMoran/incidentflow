# Entregables DevOps (Yuleidy)

Índice de los entregables del componente DevOps. Los archivos viven en su ubicación original dentro del repositorio; este índice evita duplicarlos. Para entregar una copia empaquetada ejecutar `./scripts/empaquetar.sh`, que genera `dist/entregable-devops-<fecha>.zip` con los archivos versionados.

| Entregable | Ubicación | Evidencia |
|---|---|---|
| Dockerfile (backend y frontend) | `docker/backend.Dockerfile`, `docker/frontend.Dockerfile` | `docs/evidencias/docker/` |
| Docker Compose | `compose.yaml`, `compose.dev.yaml`, `compose.test.yaml`, `compose.prod.yaml` | `docs/evidencias/docker/` |
| Proxy Nginx con HTTPS | `docker/nginx/default.conf.template` | `docs/evidencias/docker/` |
| `setup.sh` | `scripts/setup.sh` | `docs/evidencias/docker/01-setup.png` |
| `run.sh` | `scripts/run.sh` | `docs/evidencias/docker/05-run-dev.png` |
| `test.sh` | `scripts/test.sh` | `docs/evidencias/docker/12-test-smoke.png` |
| Monitoreo y fallo controlado | `scripts/monitor.sh`, `docs/monitoreo/README.md` | `docs/evidencias/monitoreo/` |
| Workflow CI/CD | `.github/workflows/ci-cd.yml`, `.github/actions/prepare-env/action.yml` | `docs/evidencias/pipeline/` |
| Configuración de ambientes | `.env.dev.example`, `.env.test.example`, `.env.prod.example`, `docs/ambientes/README.md` | `docs/evidencias/docker/` |
| Evidencia de `/health` | Endpoint `GET /health` del backend | `docs/evidencias/monitoreo/` |
| Logs | `docker compose logs`, reportes de `monitor.sh` | `docs/evidencias/monitoreo/` |
| Arquitectura | `docs/arquitectura/arquitectura.md`, `docs/arquitectura/acuerdo-tecnologico.md` | — |
| Metodología ágil | `docs/scrum/`, tablero GitHub Projects "IncidentFlow Scrum" | `docs/evidencias/scrum/` |
| Documentación del pipeline | `docs/cicd/README.md` | `docs/evidencias/pipeline/` |

## Cómo reproducirlo
```bash
./scripts/setup.sh       # dependencias, .env y certificado HTTPS
./scripts/run.sh dev     # levanta DEV y espera a /health
./scripts/test.sh        # pruebas unitarias y verificación en TEST
./scripts/monitor.sh dev --failure   # fallo controlado y recuperación
```
