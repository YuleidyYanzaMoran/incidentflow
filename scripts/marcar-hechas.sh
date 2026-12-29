#!/usr/bin/env bash
# marcar-hechas.sh — Cierra las historias indicadas y las mueve a "Hecho" en el tablero IncidentFlow Scrum.
# Uso:    ./scripts/marcar-hechas.sh 01 03 04 ...      (números PB, con o sin cero inicial)
# Requiere: gh con sesión iniciada y permiso "project" (gh auth refresh -s project).
# Salida: 0 ok | 1 alguna historia no se pudo mover | 2 uso o configuración incorrecta
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=lib.sh
. "$SCRIPT_DIR/lib.sh"

OWNER="YuleidyYanzaMoran"
REPO="$OWNER/incidentflow"
TABLERO="IncidentFlow Scrum"
ESTADO="Hecho"

if [ $# -eq 0 ] || [ "${1:-}" = "-h" ] || [ "${1:-}" = "--help" ]; then
  echo "Uso: ./scripts/marcar-hechas.sh NÚMERO [NÚMERO ...]   Ejemplo: ./scripts/marcar-hechas.sh 01 03 04"
  [ $# -eq 0 ] && exit 2
  exit 0
fi
command -v gh >/dev/null 2>&1 || die 2 "Falta 'gh' (https://cli.github.com)"

info "Buscando el tablero '$TABLERO'..."
PNUM=$(gh project list --owner "$OWNER" --format json --jq ".projects[] | select(.title==\"$TABLERO\") | .number")
[ -n "$PNUM" ] || die 2 "No se encontró el tablero. ¿Ejecutaste: gh auth refresh -s project?"
PID=$(gh project view "$PNUM" --owner "$OWNER" --format json --jq .id)
CAMPO=$(gh project field-list "$PNUM" --owner "$OWNER" --format json --jq '.fields[] | select(.name=="Status") | .id')
OPCION=$(gh project field-list "$PNUM" --owner "$OWNER" --format json --jq ".fields[] | select(.name==\"Status\") | .options[] | select(.name==\"$ESTADO\") | .id")
[ -n "$CAMPO" ] && [ -n "$OPCION" ] || die 2 "No se encontró la columna '$ESTADO' en el campo Status"

fallos=0
for n in "$@"; do
  num=$((10#$n))
  pb=$(printf 'PB-%02d' "$num")
  gh issue close "$num" --repo "$REPO" >/dev/null 2>&1 || true
  item=$(gh project item-list "$PNUM" --owner "$OWNER" --limit 200 --format json --jq ".items[] | select(.title | startswith(\"$pb \")) | .id")
  if [ -z "$item" ]; then
    warn "$pb no está en el tablero"; fallos=1; continue
  fi
  if gh project item-edit --project-id "$PID" --id "$item" --field-id "$CAMPO" --single-select-option-id "$OPCION" >/dev/null; then
    ok "$pb -> $ESTADO (issue #$num cerrado)"
  else
    err "$pb no se pudo mover"; fallos=1
  fi
done
exit "$fallos"
