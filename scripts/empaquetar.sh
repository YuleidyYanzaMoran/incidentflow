#!/usr/bin/env bash
# empaquetar.sh — Genera dist/entregable-devops-<fecha>.zip con los entregables DevOps.
# Incluye solo archivos versionados en Git (último commit): nunca .env reales ni certificados.
# Uso:    ./scripts/empaquetar.sh
# Salida: 0 ok | 1 error al empaquetar | 2 faltan dependencias
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=lib.sh
. "$SCRIPT_DIR/lib.sh"

command -v git >/dev/null 2>&1 || die 2 "Falta 'git'"
if [ -n "$(git status --porcelain)" ]; then
  warn "Hay cambios sin commit: el paquete solo incluye lo ya confirmado (git commit)."
fi

mkdir -p dist
SALIDA="dist/entregable-devops-$(date +%Y%m%d).zip"
RUTAS=(
  README.md CONTRIBUTING.md
  'compose*.yaml' '.env*.example'
  docker scripts .github
  docs/ambientes docs/arquitectura docs/cicd docs/monitoreo docs/pruebas docs/scrum
  docs/evidencias docs/entregables-devops.md
)
ARCHIVOS=()
while IFS= read -r f; do ARCHIVOS+=("$f"); done < <(git ls-files -- "${RUTAS[@]}")
[ "${#ARCHIVOS[@]}" -gt 0 ] || die 1 "No hay archivos versionados para empaquetar"

git archive --format=zip -o "$SALIDA" HEAD -- "${ARCHIVOS[@]}" || die 1 "No se pudo crear el paquete"
ok "Paquete creado: $SALIDA (${#ARCHIVOS[@]} archivos)"
info "Contiene: Dockerfile, compose, scripts, workflow, ambientes, arquitectura, monitoreo, Scrum y evidencias."
