#!/usr/bin/env bash
# lib.sh — funciones compartidas por setup.sh, run.sh y test.sh (no se ejecuta solo).

# Evita que Git Bash/MSYS2 convierta rutas como /CN=localhost.
export MSYS_NO_PATHCONV=1

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT_DIR" || exit 1   # a partir de aquí todas las rutas son relativas a la raíz del repositorio
# shellcheck disable=SC2034  # se usa en setup.sh y run.sh, que cargan este archivo
CERT_DIR="docker/nginx/certs"

info() { printf '[INFO]   %s\n' "$*"; }
ok()   { printf '[ OK ]   %s\n' "$*"; }
warn() { printf '[AVISO]  %s\n' "$*" >&2; }
err()  { printf '[ERROR]  %s\n' "$*" >&2; }
die()  { local code="$1"; shift; err "$*"; exit "$code"; }

valid_env() { case "$1" in dev|test|prod) return 0 ;; *) return 1 ;; esac; }

# Detecta el motor de contenedores. Docker tiene prioridad; Podman es la alternativa.
# Puede forzarse con CONTAINER_ENGINE=podman. Define ENGINE y COMPOSE.
# Retorna: 0 ok | 1 sin motor disponible | 2 motor sin Compose
detect_engine() {
  ENGINE=""
  COMPOSE=()
  if [ -n "${CONTAINER_ENGINE:-}" ]; then
    ENGINE="$CONTAINER_ENGINE"
  elif command -v docker >/dev/null 2>&1 && docker info >/dev/null 2>&1; then
    ENGINE="docker"
  elif command -v podman >/dev/null 2>&1; then
    ENGINE="podman"
  fi
  [ -n "$ENGINE" ] && command -v "$ENGINE" >/dev/null 2>&1 || return 1
  if [ "$ENGINE" = "docker" ]; then
    docker compose version >/dev/null 2>&1 || return 2
    COMPOSE=(docker compose)
  elif podman compose version >/dev/null 2>&1; then
    COMPOSE=(podman compose)
  elif command -v podman-compose >/dev/null 2>&1; then
    COMPOSE=(podman-compose)
  else
    return 2
  fi
  return 0
}

# Carga .env.<ambiente> en el entorno de este script.
load_env() {
  ENV_NAME="$1"
  ENV_FILE=".env.$ENV_NAME"
  [ -f "$ENV_FILE" ] || return 1
  set -a
  # shellcheck disable=SC1090
  . <(tr -d '\r' < "$ENV_FILE")
  set +a
}

# Ejecuta docker compose con los archivos del ambiente actual.
compose_run() {
  local files=(-f compose.yaml -f "compose.$ENV_NAME.yaml")
  case "${APP_SOURCE:-skeleton}" in
    skeleton) files+=(-f compose.skeleton.yaml) ;;
    backend)  files+=(-f compose.skeleton-frontend.yaml) ;;
  esac
  "${COMPOSE[@]}" --env-file "$ENV_FILE" -p "incidentflow-$ENV_NAME" "${files[@]}" "$@"
}

# Espera a que https://localhost:<HTTPS_PORT>/health responda 200. $1 = segundos máximos.
wait_health() {
  local timeout="${1:-120}" waited=0 url="https://localhost:${HTTPS_PORT}/health"
  info "Esperando $url (máx. ${timeout}s)..."
  # La salida se descarta con ">/dev/null" (lo resuelve bash); "curl -o /dev/null" falla con el curl nativo de Windows.
  until curl -ksf --max-time 5 "$url" >/dev/null 2>&1; do
    sleep 3
    waited=$((waited + 3))
    [ "$waited" -ge "$timeout" ] && return 1
  done
  ok "/health respondió correctamente tras ~${waited}s"
}
