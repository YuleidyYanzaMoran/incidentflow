#!/usr/bin/env bash
# run.sh — Inicia, detiene o consulta los servicios de IncidentFlow en un ambiente.
# Uso:    ./scripts/run.sh [dev|test|prod] [--build|--no-build] [--down] [--clean] [--status] [--logs] [-h]
# Salida: 0 ok | 1 fallo al iniciar o /health no responde | 2 configuración o uso incorrecto
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=lib.sh
. "$SCRIPT_DIR/lib.sh"

usage() {
  cat <<USO
Uso: ./scripts/run.sh [dev|test|prod] [opciones]
  (sin opción)   levanta los servicios y espera a que /health responda
  --no-build     no reconstruir imágenes
  --down         detiene y elimina los contenedores
  --clean        con --down, elimina también los volúmenes (borra los datos)
  --status       muestra el estado de los servicios y consulta /health
  --logs         sigue los logs de los servicios
USO
}

ENV_NAME="dev"; ACTION="up"; BUILD=1; CLEAN=0; GOT_ENV=0
while [ $# -gt 0 ]; do
  case "$1" in
    dev|test|prod) if [ "$GOT_ENV" -eq 1 ]; then err "Indica un solo ambiente"; exit 2; fi
                   ENV_NAME="$1"; GOT_ENV=1; shift ;;
    --build) BUILD=1; shift ;;
    --no-build) BUILD=0; shift ;;
    --down) ACTION="down"; shift ;;
    --clean) CLEAN=1; shift ;;
    --status) ACTION="status"; shift ;;
    --logs) ACTION="logs"; shift ;;
    -h|--help) usage; exit 0 ;;
    *) err "Opción desconocida: $1"; usage; exit 2 ;;
  esac
done

load_env "$ENV_NAME" || die 2 "Falta .env.$ENV_NAME. Ejecuta primero: ./scripts/setup.sh"
[ -f "$CERT_DIR/server.crt" ] || die 2 "Faltan los certificados HTTPS. Ejecuta primero: ./scripts/setup.sh"

set +e; detect_engine; rc=$?; set -e
case "$rc" in
  1) die 2 "No hay motor de contenedores disponible (¿Docker Desktop está abierto?)" ;;
  2) die 2 "El motor '$ENGINE' no tiene Compose disponible" ;;
esac
info "Ambiente=$ENV_NAME | motor=$ENGINE | fuente=${APP_SOURCE:-skeleton} | HTTPS=$HTTPS_PORT"

compose_run config -q || die 2 "La configuración de Compose no es válida"

case "$ACTION" in
  up)
    args=(up -d)
    [ "$BUILD" -eq 1 ] && args+=(--build)
    info "Iniciando servicios..."
    compose_run "${args[@]}" || die 1 "No se pudieron iniciar los servicios (revisa: ./scripts/run.sh $ENV_NAME --logs)"
    if ! wait_health 120; then
      err "/health no respondió a tiempo. Últimos logs:"
      compose_run logs --tail=40 || true
      exit 1
    fi
    compose_run ps
    ok "IncidentFlow disponible en https://localhost:${HTTPS_PORT}"
    info "Certificado autofirmado: el navegador mostrará una advertencia; es esperable."
    ;;
  down)
    args=(down)
    [ "$CLEAN" -eq 1 ] && args+=(-v)
    compose_run "${args[@]}" && ok "Servicios detenidos ($ENV_NAME)"
    ;;
  status)
    compose_run ps
    if curl -ksf --max-time 5 "https://localhost:${HTTPS_PORT}/health"; then echo; ok "/health responde"; else echo; warn "/health no responde"; exit 1; fi
    ;;
  logs)
    compose_run logs -f --tail=100
    ;;
esac
