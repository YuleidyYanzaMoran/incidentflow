#!/usr/bin/env bash
# cargar-backlog.sh — Crea los 28 issues del Product Backlog en GitHub,
# los agrega al proyecto "IncidentFlow Scrum" y completa ID, Puntos, Sprint y Status.
#
# Requisitos: gh instalado, `gh auth login` hecho y `gh auth refresh -s project`.
# Uso:   ./scripts/cargar-backlog.sh            (crea todo)
#        DRY_RUN=1 ./scripts/cargar-backlog.sh  (solo muestra lo que haría)
# IMPORTANTE: ejecútalo UNA sola vez; si lo repites se duplican los issues.

set -euo pipefail

OWNER="YuleidyYanzaMoran"
REPO="$OWNER/incidentflow"
PROJECT_TITLE="IncidentFlow Scrum"
DRY_RUN="${DRY_RUN:-0}"

info() { echo "[INFO] $*"; }
fail() { echo "[ERROR] $*" >&2; exit 1; }

command -v gh >/dev/null 2>&1 || fail "No se encontró 'gh'. Instálalo desde https://cli.github.com"
gh auth status >/dev/null 2>&1 || fail "No has iniciado sesión. Ejecuta: gh auth login"

# --- Datos del backlog: ID|Título|Requerimiento|Prioridad|Puntos|Sprint|Responsable
read -r -d '' BACKLOG <<'DATA' || true
PB-01|Crear repositorio GitHub y estructura de carpetas|N/A|M|2|0|Yuleidy
PB-02|Definir roles Scrum y Product Goal|N/A|M|2|0|Equipo
PB-03|Crear y priorizar Product Backlog y tablero|N/A|M|3|0|Yuleidy / PO
PB-04|Acordar tecnologías y documentar la arquitectura (diagrama)|N/A|M|5|0|Yuleidy, Franklin
PB-05|Redactar plan de pruebas|N/A|M|5|0|Marco
PB-06|Registro de usuarios|RF01|M|3|1|Franklin
PB-07|Inicio y cierre de sesión (contraseñas con hash)|RF02, RNF03|M|5|1|Franklin
PB-08|Registro de incidencias|RF03|M|5|1|Franklin
PB-09|Consulta de incidencias|RF04|M|3|1|Franklin
PB-10|Implementar reglas de negocio 1 a 6|Reglas de negocio|M|5|1|Franklin
PB-11|Configurar ambientes DEV, TEST y PROD|RNF04|M|5|1|Yuleidy
PB-12|Scripts setup.sh, run.sh y test.sh|RNF06|M|5|1|Yuleidy
PB-13|Contenerización: Dockerfile y compose.yaml|RNF04|M|8|1|Yuleidy
PB-14|Pruebas unitarias iniciales (mínimo 8)|RNF06|M|5|1|Marco
PB-15|Gestión de incidencias: actualizar, asignar responsable y estados|RF05, RF06, RF07|M|8|2|Franklin
PB-16|Búsqueda y filtrado de incidencias|RF08|M|3|2|Franklin
PB-17|Workflow GitHub Actions: dependencias, análisis estático y pruebas|RNF06|M|5|2|Yuleidy, Marco
PB-18|Pipeline: build, validar Compose, despliegue demo, verificación y reporte|RNF06|M|8|2|Yuleidy
PB-19|Endpoint /health y logging estructurado|RNF08|M|3|2|Franklin, Yuleidy
PB-20|Pruebas de integración|N/A|M|5|2|Marco
PB-21|Historial de cambios de incidencias|RF09|S|5|3|Franklin
PB-22|Panel de indicadores|RF10|S|5|3|Franklin
PB-23|Métricas básicas y prueba de fallo controlado con recuperación|RNF08|M|3|3|Yuleidy
PB-24|Pruebas de sistema, OO y valores límite (mínimo 25 casos)|N/A|M|8|3|Marco
PB-25|Pruebas de carga y estrés con JMeter|RNF02|M|5|3|Marco
PB-26|Matriz de trazabilidad requerimientos y casos de prueba|RNF07|M|3|3|Marco
PB-27|Registro de defectos y validación funcional|N/A|M|3|3|Marco
PB-28|Informe, evidencias y defensa (20 min)|N/A|M|8|3|Todos
DATA

if [ "$DRY_RUN" = "1" ]; then
  info "MODO PRUEBA: no se creará nada."
  echo "$BACKLOG" | while IFS='|' read -r id title req prio pts sprint resp; do
    echo "  $id | $title | $req | $prio | $pts pts | Sprint $sprint | $resp"
  done
  exit 0
fi

info "Buscando el proyecto '$PROJECT_TITLE'..."
PNUM=$(gh project list --owner "$OWNER" --format json \
  --jq ".projects[] | select(.title==\"$PROJECT_TITLE\") | .number")
[ -n "$PNUM" ] || fail "No se encontró el proyecto. Revisa el nombre y que hayas ejecutado: gh auth refresh -s project"
PID=$(gh project view "$PNUM" --owner "$OWNER" --format json --jq .id)
info "Proyecto número $PNUM"

field_id() {
  gh project field-list "$PNUM" --owner "$OWNER" --format json \
    --jq ".fields[] | select(.name==\"$1\") | .id"
}
status_option() {
  gh project field-list "$PNUM" --owner "$OWNER" --format json \
    --jq ".fields[] | select(.name==\"Status\") | .options[] | select(.name==\"$1\") | .id"
}
sprint_id() {
  gh api graphql -f id="$PID" -f query='
    query($id:ID!){ node(id:$id){ ... on ProjectV2 { field(name:"Sprint"){
      ... on ProjectV2IterationField { configuration { iterations { id title } } } } } } }' \
    --jq ".data.node.field.configuration.iterations[] | select(.title==\"Sprint $1\") | .id"
}

F_ID=$(field_id "ID"); F_PTS=$(field_id "Puntos"); F_SPRINT=$(field_id "Sprint"); F_STATUS=$(field_id "Status")
S_BACKLOG=$(status_option "Backlog"); S_SPRINTBL=$(status_option "Sprint Backlog")
for v in F_ID F_PTS F_SPRINT F_STATUS S_BACKLOG S_SPRINTBL; do
  [ -n "${!v}" ] || fail "No se encontró '$v'. Revisa los nombres de campos y columnas del proyecto."
done

declare -A SPRINT_IDS
for n in 0 1 2 3; do
  SPRINT_IDS[$n]=$(sprint_id "$n")
  [ -n "${SPRINT_IDS[$n]}" ] || fail "No existe la iteración 'Sprint $n' en el campo Sprint. Créala en Settings del proyecto."
done

gh label create historia --repo "$REPO" --color 1D76DB --description "Historia de usuario" --force >/dev/null

echo "$BACKLOG" | while IFS='|' read -r id title req prio pts sprint resp; do
  body="**ID backlog:** $id
**Requerimiento:** $req
**Prioridad (MoSCoW):** $prio
**Puntos:** $pts
**Sprint:** $sprint
**Responsable propuesto:** $resp

**Criterios de aceptación**
- [ ] (completar en el Sprint Planning)"

  info "Creando $id..."
  url=$(gh issue create --repo "$REPO" --title "$id $title" --body "$body" --label historia)
  item=$(gh project item-add "$PNUM" --owner "$OWNER" --url "$url" --format json --jq .id)

  gh project item-edit --project-id "$PID" --id "$item" --field-id "$F_ID" --text "$id" >/dev/null
  gh project item-edit --project-id "$PID" --id "$item" --field-id "$F_PTS" --number "$pts" >/dev/null
  gh project item-edit --project-id "$PID" --id "$item" --field-id "$F_SPRINT" --iteration-id "${SPRINT_IDS[$sprint]}" >/dev/null
  if [ "$sprint" = "0" ]; then st="$S_SPRINTBL"; else st="$S_BACKLOG"; fi
  gh project item-edit --project-id "$PID" --id "$item" --field-id "$F_STATUS" --single-select-option-id "$st" >/dev/null
done

info "Listo. Revisa el tablero: https://github.com/users/$OWNER/projects/$PNUM"
