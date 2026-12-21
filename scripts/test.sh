#!/usr/bin/env bash
# test.sh — Ejecuta las pruebas automatizadas de IncidentFlow.
#   unit  : dotnet test sobre los proyectos de pruebas (tests/ y backend/), con cobertura.
#   smoke : levanta el ambiente TEST, verifica /health y la página principal, y lo elimina.
# Uso:    ./scripts/test.sh [--unit] [--smoke] [--strict] [-h]   (sin opciones: ambas fases)
# Salida: 0 todo bien | 1 alguna prueba falló | 2 faltan dependencias o uso incorrecto
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=lib.sh
. "$SCRIPT_DIR/lib.sh"

usage() {
  cat <<USO
Uso: ./scripts/test.sh [--unit] [--smoke] [--strict]
  --unit     solo pruebas unitarias y de integración (dotnet test)
  --smoke    solo verificación del despliegue en el ambiente TEST
  --strict   falla si no existe ningún proyecto de pruebas
USO
}

RUN_UNIT=0; RUN_SMOKE=0; STRICT=0
while [ $# -gt 0 ]; do
  case "$1" in
    --unit) RUN_UNIT=1; shift ;;
    --smoke) RUN_SMOKE=1; shift ;;
    --strict) STRICT=1; shift ;;
    -h|--help) usage; exit 0 ;;
    *) err "Opción desconocida: $1"; usage; exit 2 ;;
  esac
done
if [ "$RUN_UNIT" -eq 0 ] && [ "$RUN_SMOKE" -eq 0 ]; then RUN_UNIT=1; RUN_SMOKE=1; fi

FAILED=0
mkdir -p reports/tests

unit_tests() {
  info "== Pruebas unitarias y de integración =="
  command -v dotnet >/dev/null 2>&1 || die 2 "Falta 'dotnet' (SDK 11) para ejecutar las pruebas"
  local projects=()
  while IFS= read -r p; do projects+=("$p"); done < <(find tests backend -name '*.csproj' -ipath '*test*' 2>/dev/null | sort)
  if [ "${#projects[@]}" -eq 0 ]; then
    if [ "$STRICT" -eq 1 ]; then err "No se encontraron proyectos de pruebas"; FAILED=1; else warn "No se encontraron proyectos de pruebas (se omite esta fase)"; fi
    return 0
  fi
  local p
  for p in "${projects[@]}"; do
    info "dotnet test $p"
    if dotnet test "$p" --nologo \
        --logger "trx;LogFileName=$(basename "$p" .csproj).trx" \
        --results-directory reports/tests --collect:"XPlat Code Coverage"; then
      ok "Pruebas correctas: $p"
    else
      err "Pruebas fallidas: $p"; FAILED=1
    fi
  done
}

smoke_check() { # $1 = nombre, $2 = URL
  local code
  code=$(curl -ks -w '\n%{http_code}' --max-time 10 "$2" 2>/dev/null | tail -n 1 | tr -d '\r' || true)
  if [ "$code" = "200" ]; then ok "$1 -> 200"; echo "OK   $1 $2" >> reports/smoke.txt
  else err "$1 -> $code"; echo "FAIL $1 $2 ($code)" >> reports/smoke.txt; FAILED=1; fi
}

smoke_tests() {
  info "== Verificación del despliegue (ambiente TEST) =="
  load_env test || die 2 "Falta .env.test. Ejecuta primero: ./scripts/setup.sh"
  : > reports/smoke.txt
  trap '"$SCRIPT_DIR/run.sh" test --down --clean >/dev/null 2>&1 || true' EXIT
  if ! "$SCRIPT_DIR/run.sh" test; then
    err "No se pudo levantar el ambiente TEST"; FAILED=1; return 0
  fi
  smoke_check "GET /health" "https://localhost:${HTTPS_PORT}/health"
  smoke_check "GET /"       "https://localhost:${HTTPS_PORT}/"
  set +e; detect_engine; set -e
  compose_run logs --no-color --tail=200 > reports/smoke-logs.txt 2>&1 || true
  info "Evidencia guardada en reports/smoke.txt y reports/smoke-logs.txt"
}

[ "$RUN_UNIT" -eq 1 ] && unit_tests
[ "$RUN_SMOKE" -eq 1 ] && smoke_tests

if [ "$FAILED" -eq 0 ]; then ok "Todas las pruebas finalizaron correctamente"; exit 0; fi
err "Hay pruebas fallidas. Revisa los mensajes anteriores y la carpeta reports/"
exit 1
