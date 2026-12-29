#!/usr/bin/env bash
# monitor.sh — Monitoreo y verificación del despliegue de IncidentFlow.
#   --snapshot  (por defecto) estado de los servicios, /health con tiempos, recursos y resumen de logs.
#   --failure   fallo controlado: detiene un servicio, detecta el fallo, muestra los logs,
#               lo restaura y verifica la recuperación midiendo los tiempos.
# Uso:    ./scripts/monitor.sh [dev|test|prod] [--snapshot|--failure] [--service backend|db|frontend] [-h]
# Salida: 0 ok | 1 el servicio no se recuperó o /health no responde | 2 configuración o uso incorrecto
# Los reportes se guardan en reports/ (cópialos a docs/evidencias/monitoreo/ como evidencia).
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=lib.sh
. "$SCRIPT_DIR/lib.sh"

usage() {
  cat <<USO
Uso: ./scripts/monitor.sh [dev|test|prod] [opciones]
  --snapshot            muestra y guarda el estado actual (por defecto)
  --failure             ejecuta la prueba de fallo controlado y recuperación
  --service NOMBRE      servicio a detener en --failure: backend (por defecto), db o frontend
USO
}

ENV_NAME="dev"; MODE="snapshot"; SERVICE="backend"; GOT_ENV=0
while [ $# -gt 0 ]; do
  case "$1" in
    dev|test|prod) if [ "$GOT_ENV" -eq 1 ]; then err "Indica un solo ambiente"; exit 2; fi
                   ENV_NAME="$1"; GOT_ENV=1; shift ;;
    --snapshot) MODE="snapshot"; shift ;;
    --failure) MODE="failure"; shift ;;
    --service) SERVICE="${2:-}"; shift 2 || true ;;
    -h|--help) usage; exit 0 ;;
    *) err "Opción desconocida: $1"; usage; exit 2 ;;
  esac
done
case "$SERVICE" in backend|db|frontend) ;; *) err "Servicio inválido: '$SERVICE'"; usage; exit 2 ;; esac

load_env "$ENV_NAME" || die 2 "Falta .env.$ENV_NAME. Ejecuta primero: ./scripts/setup.sh"
set +e; detect_engine; rc=$?; set -e
case "$rc" in
  1) die 2 "No hay motor de contenedores disponible (¿Docker Desktop está abierto?)" ;;
  2) die 2 "El motor '$ENGINE' no tiene Compose disponible" ;;
esac

BASE_URL="https://localhost:${HTTPS_PORT}"
HEALTH_URL="$BASE_URL/health"
# El frontend no participa en /health: su fallo se detecta consultando la página principal.
if [ "$SERVICE" = "frontend" ]; then PROBE_URL="$BASE_URL/"; else PROBE_URL="$HEALTH_URL"; fi

# Imprime "<código HTTP> <segundos>" de una consulta a $1.
probe() {
  curl -ks -w '\n%{http_code} %{time_total}' --max-time 10 "$1" 2>/dev/null | tail -n 1 | tr -d '\r' || true
}

snapshot() {
  local code t i ids=()
  echo "== Monitoreo de IncidentFlow ($ENV_NAME) — $(date '+%Y-%m-%d %H:%M:%S') =="
  echo
  echo "-- Servicios --"
  compose_run ps || true
  echo
  echo "-- /health: 5 mediciones --"
  for i in 1 2 3 4 5; do
    read -r code t <<<"$(probe "$HEALTH_URL")"
    echo "medición $i: HTTP ${code:-000} en ${t:-?} s"
    sleep 1
  done
  echo
  echo "-- Respuesta de /health --"
  curl -ks --max-time 10 "$HEALTH_URL" || true
  echo
  echo
  echo "-- Uso de recursos --"
  while IFS= read -r line; do ids+=("$line"); done < <(compose_run ps -q 2>/dev/null || true)
  if [ "${#ids[@]}" -gt 0 ]; then
    "$ENGINE" stats --no-stream --format 'table {{.Name}}\t{{.CPUPerc}}\t{{.MemUsage}}' "${ids[@]}" || true
  fi
  echo
  echo "-- Peticiones atendidas por Nginx, según el código HTTP --"
  compose_run logs --no-color nginx 2>/dev/null | grep -oE '" [0-9]{3} ' | sort | uniq -c | sort -rn || echo "sin peticiones registradas"
  echo
  echo "-- Errores y advertencias recientes del backend (últimas 300 líneas) --"
  compose_run logs --no-color --tail=300 backend 2>/dev/null | grep -iE 'error|fail|crit|exception|warn' | tail -8 || echo "sin errores ni advertencias recientes"
}

failure_demo() {
  local t0 code t tdet=-1 trec=-1 i
  echo "== Fallo controlado: se detiene '$SERVICE' en $ENV_NAME — $(date '+%Y-%m-%d %H:%M:%S') =="
  echo
  echo "[1] Estado inicial"
  read -r code t <<<"$(probe "$PROBE_URL")"
  echo "    $PROBE_URL -> HTTP ${code:-000} en ${t:-?} s"
  if [ "${code:-000}" != "200" ]; then err "El sistema no estaba sano antes de la prueba"; return 1; fi

  echo
  echo "[2] Se detiene el servicio '$SERVICE'"
  t0=$(date +%s)
  compose_run stop "$SERVICE"

  echo
  echo "[3] Detección del fallo: se consulta cada 2 s (máximo 60 s)"
  for i in $(seq 1 30); do
    read -r code t <<<"$(probe "$PROBE_URL")"
    echo "    t+$(($(date +%s) - t0)) s -> HTTP ${code:-000}"
    if [ "${code:-000}" != "200" ]; then tdet=$(($(date +%s) - t0)); break; fi
    sleep 2
  done

  echo
  echo "[4] Qué informan los registros durante el fallo"
  echo "--- estado de los contenedores"
  compose_run ps -a || true
  echo "--- últimas líneas de Nginx"
  compose_run logs --no-color --tail=6 nginx || true
  echo "--- últimas líneas de $SERVICE"
  compose_run logs --no-color --tail=6 "$SERVICE" || true

  echo
  echo "[5] Restauración: se inicia '$SERVICE'"
  local t1; t1=$(date +%s)
  compose_run start "$SERVICE"

  echo
  echo "[6] Verificación de la recuperación: se consulta cada 3 s (máximo 180 s)"
  for i in $(seq 1 60); do
    read -r code t <<<"$(probe "$PROBE_URL")"
    echo "    t+$(($(date +%s) - t1)) s -> HTTP ${code:-000}"
    if [ "${code:-000}" = "200" ]; then trec=$(($(date +%s) - t1)); break; fi
    sleep 3
  done

  echo
  echo "== Resumen =="
  if [ "$tdet" -ge 0 ]; then echo "Fallo detectado a los ${tdet} s de detener el servicio."; else warn "El fallo no se reflejó en $PROBE_URL"; fi
  if [ "$trec" -ge 0 ]; then
    echo "Servicio recuperado ${trec} s después de iniciarlo: $PROBE_URL responde 200."
    compose_run ps || true
    return 0
  fi
  err "El servicio no se recuperó en 180 s"
  return 1
}

mkdir -p reports
STAMP="$(date +%Y%m%d-%H%M%S)"
case "$MODE" in
  snapshot) OUT="reports/monitoreo-${ENV_NAME}-${STAMP}.txt" ;;
  failure)  OUT="reports/fallo-controlado-${ENV_NAME}-${SERVICE}-${STAMP}.txt" ;;
esac
exec > >(tee "$OUT") 2>&1

set +e
if [ "$MODE" = "snapshot" ]; then snapshot; status=0; else failure_demo; status=$?; fi
set -e
sleep 1
echo
if [ "$status" -eq 0 ]; then ok "Reporte guardado en $OUT"; else err "Prueba fallida. Reporte en $OUT"; fi
exit "$status"
