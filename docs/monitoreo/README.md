# Monitoreo y verificación del despliegue de IncidentFlow

Cubre la Actividad 7 de DevOps (endpoint `/health`, logs, errores relevantes, métricas básicas y recuperación ante un fallo controlado) y el requerimiento RNF08.

## 1. Fuentes de información

| Fuente | Qué aporta | Cómo verla |
|---|---|---|
| `GET /health` | Estado del backend y de sus **dos** bases de datos (200 = sano, 503 = fallo) | `curl -k https://localhost:8443/health` |
| Registros del backend | Peticiones atendidas, errores y eventos relevantes | `docker compose ... logs backend` |
| Registros de Nginx | Cada petición con su código HTTP; un 502 indica que el backend no responde | `docker compose ... logs nginx` |
| Registros de PostgreSQL | Arranque, conexiones y errores de la base | `docker compose ... logs db` |
| Estado de los contenedores | `healthy` o `unhealthy` según los healthchecks de Compose | `./scripts/run.sh dev --status` |
| Módulo de auditoría de la aplicación | Eventos y cambios de negocio, en una base separada | Interfaz web y API `/api/auditoria` |

Los registros de los contenedores se rotan automáticamente (10 MB por archivo, 3 archivos).

## 2. Herramienta: `scripts/monitor.sh`

```bash
./scripts/monitor.sh dev                       # foto del estado actual (--snapshot)
./scripts/monitor.sh dev --failure             # fallo controlado: se detiene el backend
./scripts/monitor.sh dev --failure --service db        # fallo de la base de datos
./scripts/monitor.sh dev --failure --service frontend  # fallo del frontend
```

Cada ejecución guarda un reporte en `reports/`. Para conservarlo como evidencia:
```bash
cp reports/fallo-controlado-*.txt reports/monitoreo-*.txt docs/evidencias/monitoreo/
```

### Métricas básicas que registra `--snapshot`
- Código HTTP y tiempo de respuesta de `/health` (5 mediciones).
- Uso de CPU y memoria de cada contenedor (`docker stats`).
- Peticiones atendidas por Nginx, agrupadas por código HTTP (200, 4xx, 5xx).
- Errores y advertencias recientes del backend.

### Fallo controlado (`--failure`)
Responde a las cuatro preguntas del enunciado:

| Pregunta | Cómo se responde |
|---|---|
| 1. ¿Cómo se detecta el fallo? | Se consulta `/health` cada 2 s; al detener el backend, Nginx responde **502** y el script registra los segundos hasta detectarlo. Al detener la base, `/health` responde **503** |
| 2. ¿Qué información dan los logs? | El script muestra el estado de los contenedores (`exited`) y las últimas líneas de Nginx (502) y del servicio detenido |
| 3. ¿Cómo se restaura? | `docker compose start <servicio>` |
| 4. ¿Cómo se verifica la recuperación? | Se consulta `/health` cada 3 s hasta recibir 200 y se registra el tiempo de recuperación |

## 3. Procedimiento para las evidencias (carpeta `docs/evidencias/monitoreo/`)

| Archivo | Cómo obtenerla |
|---|---|
| `01-health-ok.png` | Navegador en `https://localhost:8443/health` con la respuesta del backend |
| `02-snapshot.png` | Captura de la terminal con `./scripts/monitor.sh dev` |
| `03-fallo-backend.png` | Captura de `./scripts/monitor.sh dev --failure` (pasos 1 a 6 y resumen) |
| `04-fallo-db.png` | Captura de `./scripts/monitor.sh dev --failure --service db` |
| `05-logs-backend.png` | `docker compose ... logs --tail=30 backend` |
| `06-logs-nginx.png` | `docker compose ... logs --tail=30 nginx`, mostrando los códigos 502 durante el fallo |
| `07-pipeline-recuperacion.png` | Paso "Prueba de recuperación ante un fallo controlado" del pipeline |
| `08-reportes.png` | Los archivos `.txt` de `reports/` o de la carpeta de evidencias |

## 4. Cómo se relaciona con el pipeline
El trabajo `deploy-demo` de `.github/workflows/ci-cd.yml` repite la misma prueba de forma automática en cada ejecución: detiene el backend, comprueba que `/health` deja de responder 200, lo reinicia y espera la recuperación. Sus resultados quedan en el artefacto `reports-deploy` (`recuperacion.txt`).

## 5. Análisis para el informe (sección 11)
- **Detección:** el fallo del backend se detecta de inmediato por el 502 de Nginx; el de la base, por el 503 de `/health`, que comprueba ambas bases.
- **Diagnóstico:** los registros de Nginx indican que el problema está aguas arriba; los del servicio, la causa; `docker compose ps -a` muestra el estado `exited`.
- **Recuperación:** el reinicio del contenedor basta; Nginx resuelve de nuevo el DNS cada 5 s y no conserva IP antiguas.
- **Mejoras propuestas:** reinicio automático ante fallos de salud (`autoheal`), alertas por correo, y métricas con Prometheus y Grafana.
