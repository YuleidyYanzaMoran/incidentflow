#!/usr/bin/env bash
# setup.sh — Prepara el entorno local de IncidentFlow.
#   1) Verifica dependencias.  2) Crea .env.dev/.env.test/.env.prod con secretos aleatorios.
#   3) Genera el certificado HTTPS autofirmado para Nginx.
# Uso:    ./scripts/setup.sh [--env dev|test|prod|all] [--force-certs] [-h]
# Salida: 0 listo | 1 error | 2 faltan dependencias o uso incorrecto
set -euo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=lib.sh
. "$SCRIPT_DIR/lib.sh"

usage() {
  cat <<USO
Uso: ./scripts/setup.sh [--env dev|test|prod|all] [--force-certs]
  --env           ambiente a preparar (por defecto: all)
  --force-certs   regenerar el certificado aunque ya exista
USO
}

TARGET="all"
FORCE_CERTS=0
while [ $# -gt 0 ]; do
  case "$1" in
    --env) TARGET="${2:-}"; shift 2 || true ;;
    --force-certs) FORCE_CERTS=1; shift ;;
    -h|--help) usage; exit 0 ;;
    *) err "Opción desconocida: $1"; usage; exit 2 ;;
  esac
done
if [ "$TARGET" != "all" ] && ! valid_env "$TARGET"; then
  err "Ambiente inválido: '$TARGET'"; usage; exit 2
fi

info "== 1/3 Verificando dependencias =="
missing=0
need() {
  if command -v "$1" >/dev/null 2>&1; then ok "$1 encontrado"; else err "Falta '$1': $2"; missing=1; fi
}
need git "https://git-scm.com"
need curl "necesario para verificar /health"
need openssl "necesario para generar el certificado HTTPS"

set +e; detect_engine; rc=$?; set -e
case "$rc" in
  0) ok "Motor de contenedores: $ENGINE (${COMPOSE[*]})" ;;
  1) err "No hay motor de contenedores disponible. Abre Docker Desktop o instala Podman."; missing=1 ;;
  2) err "El motor '$ENGINE' no tiene Compose disponible."; missing=1 ;;
esac
command -v dotnet >/dev/null 2>&1 && ok "dotnet $(dotnet --version)" || warn "dotnet no encontrado (solo necesario para pruebas unitarias locales)"
command -v node   >/dev/null 2>&1 && ok "node $(node --version)"     || warn "node no encontrado (solo necesario para desarrollar el frontend)"
[ "$missing" -eq 0 ] || die 2 "Instala las dependencias marcadas y vuelve a ejecutar setup.sh"

info "== 2/3 Archivos de configuración por ambiente =="
create_env() {
  local e="$1" example=".env.$1.example" target=".env.$1"
  [ -f "$example" ] || die 1 "No existe la plantilla $example"
  if [ -f "$target" ]; then info "$target ya existe (no se modifica)"; return 0; fi
  cp "$example" "$target"
  while grep -q '__GENERAR__' "$target"; do
    sed -i "0,/__GENERAR__/s//$(openssl rand -hex 24)/" "$target"
  done
  ok "$target creado con secretos aleatorios (no se sube a Git)"
}
if [ "$TARGET" = "all" ]; then
  for e in dev test prod; do create_env "$e"; done
else
  create_env "$TARGET"
fi

info "== 3/3 Certificado HTTPS autofirmado =="
mkdir -p "$CERT_DIR" reports
if [ -f "$CERT_DIR/server.crt" ] && [ -f "$CERT_DIR/server.key" ] && [ "$FORCE_CERTS" -eq 0 ]; then
  info "Certificado existente (usa --force-certs para regenerarlo)"
else
  ssl_log="$(mktemp)"
  gen_cert() {  # $1 = opción para no cifrar la clave (-noenc en OpenSSL 3+, -nodes en versiones antiguas)
    # Configuración propia: no depende de ningún openssl.cnf del sistema.
    cat > "$CERT_DIR/.openssl.cnf" <<'CNF'
[req]
distinguished_name = dn
x509_extensions = v3
prompt = no
[dn]
CN = localhost
[v3]
subjectAltName = DNS:localhost,IP:127.0.0.1
basicConstraints = CA:FALSE
CNF
    # 'env -u OPENSSL_CONF' ignora una variable de entorno mal configurada (p. ej. la que deja PostgreSQL ODBC).
    env -u OPENSSL_CONF openssl req -x509 -newkey rsa:2048 "$1" -days 365 \
      -config "$CERT_DIR/.openssl.cnf" \
      -keyout "$CERT_DIR/server.key" -out "$CERT_DIR/server.crt" 2>>"$ssl_log"
  }
  if ! gen_cert -noenc && ! gen_cert -nodes; then
    err "openssl no pudo generar el certificado. Detalle:"
    cat "$ssl_log" >&2
    rm -f "$ssl_log"
    die 1 "Falló la generación del certificado (versión: $(openssl version))"
  fi
  rm -f "$ssl_log" "$CERT_DIR/.openssl.cnf"
  ok "Certificado generado en $CERT_DIR/ (válido 365 días)"
fi

ok "Entorno listo."
info "Siguiente paso: ./scripts/run.sh dev"
