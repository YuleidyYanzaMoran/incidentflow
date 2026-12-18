# Flujo de trabajo Git

## Ramas
- `main`: versión estable (demostración/producción). Solo se actualiza mediante Pull Request.
- `develop`: integración del sprint.
- `feature/PB-XX-descripcion`: una rama por historia del backlog.

## Commits (convención)
`tipo(PB-XX): descripción` — tipos: `feat`, `fix`, `docs`, `test`, `ci`, `chore`.
Ejemplo: `ci(PB-21): agregar workflow de GitHub Actions`

## Pull Requests
1. Abrir PR hacia `develop` referenciando la historia (`Closes #N`).
2. Al menos una aprobación de otro integrante.
3. El pipeline CI debe estar en verde antes de fusionar.

## Definition of Done
- Código revisado en PR y fusionado en `develop`.
- Pruebas automatizadas asociadas pasan en CI.
- Sin credenciales en el repositorio.
- Documentación o evidencia actualizada.
