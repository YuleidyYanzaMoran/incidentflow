# Product Backlog — IncidentFlow

Prioridad MoSCoW: **M** debe, **S** debería, **C** podría. Puntos: escala Fibonacci. Responsables: propuesta inicial, a validar en Sprint Planning.

| ID | Historia / Tarea | Req. | Prio | Pts | Sprint | Resp. |
|---|---|---|---|---|---|---|
| PB-01 | Crear repositorio GitHub, estructura de carpetas y ramas | — | M | 2 | 0 | Yuleidy |
| PB-02 | Definir roles Scrum y Product Goal | — | M | 2 | 0 | Equipo |
| PB-03 | Crear y priorizar Product Backlog y tablero | — | M | 3 | 0 | Yuleidy / PO |
| PB-04 | Acordar tecnologías, puertos y estructura de proyecto | — | M | 2 | 0 | Yuleidy, Franklin |
| PB-05 | Diagrama y documentación de arquitectura | — | M | 3 | 0 | Yuleidy |
| PB-06 | Redactar plan de pruebas | — | M | 5 | 0-1 | Marco |
| PB-07 | Como usuario, registrarme con datos básicos | RF01 | M | 3 | 1 | Franklin |
| PB-08 | Como usuario, iniciar y cerrar sesión (contraseñas con hash) | RF02, RNF03 | M | 5 | 1 | Franklin |
| PB-09 | Como usuario, crear incidencia con título, descripción, prioridad y fecha | RF03 | M | 5 | 1 | Franklin |
| PB-10 | Como usuario, consultar el listado y detalle de incidencias | RF04 | M | 3 | 1 | Franklin |
| PB-11 | Implementar reglas de negocio 1–6 | Reglas | M | 5 | 1-2 | Franklin |
| PB-12 | Configurar ambientes DEV, TEST y PROD con variables de entorno | RNF04 | M | 5 | 1 | Yuleidy |
| PB-13 | Scripts `setup.sh`, `run.sh`, `test.sh` | RNF06 | M | 5 | 1 | Yuleidy |
| PB-14 | Dockerfile (backend y frontend) | RNF04 | M | 5 | 1 | Yuleidy |
| PB-15 | `compose.yaml` con app, frontend y base de datos | RNF04 | M | 5 | 1 | Yuleidy |
| PB-16 | Pruebas unitarias iniciales (≥ 8) | RNF06 | M | 5 | 1-2 | Marco |
| PB-17 | Actualizar incidencia (datos y estado) | RF05 | M | 3 | 2 | Franklin |
| PB-18 | Asignar responsable a una incidencia | RF06 | M | 3 | 2 | Franklin |
| PB-19 | Gestión de estados: pendiente, en proceso, resuelta, cerrada | RF07 | M | 3 | 2 | Franklin |
| PB-20 | Buscar y filtrar por prioridad, responsable o estado | RF08 | M | 3 | 2 | Franklin |
| PB-21 | Workflow GitHub Actions: checkout, dependencias, análisis estático, pruebas | RNF06 | M | 5 | 2 | Yuleidy, Marco |
| PB-22 | Pipeline: build de imagen, validación de Compose, despliegue demo y verificación, reporte | RNF06 | M | 8 | 2 | Yuleidy |
| PB-23 | Endpoint `/health` y logging estructurado | RNF08 | M | 3 | 2 | Franklin, Yuleidy |
| PB-24 | Pruebas de integración (BD, API, auth, contenedores) | — | M | 5 | 2 | Marco |
| PB-25 | Historial de cambios de incidencias | RF09 | S | 5 | 3 | Franklin |
| PB-26 | Panel de indicadores | RF10 | S | 5 | 3 | Franklin |
| PB-27 | Métricas básicas y prueba de fallo controlado con recuperación | RNF08 | M | 3 | 3 | Yuleidy |
| PB-28 | Pruebas de sistema, OO y valores límite (casos ≥ 25) | — | M | 8 | 3 | Marco |
| PB-29 | Pruebas de carga y estrés con JMeter | RNF02 | M | 5 | 3 | Marco |
| PB-30 | Matriz de trazabilidad requerimientos ↔ casos | RNF07 | M | 3 | 3 | Marco |
| PB-31 | Registro de defectos y validación funcional | — | M | 3 | 3 | Marco |
| PB-32 | Documentación DevOps, evidencias e informe | — | M | 8 | 3 | Todos |
| PB-33 | Preparar y ensayar defensa (20 min) | — | M | 3 | 3 | Todos |
| PB-34 | Despliegue 100 % automático (valor agregado) | — | C | 5 | 3 | Yuleidy |

## Dependencias críticas
- PB-04 (tecnologías) bloquea PB-12 a PB-15.
- PB-14/15 (Docker) bloquea PB-22 (pipeline) y PB-29 (JMeter sobre contenedores).
- PB-23 (`/health`) requiere que Franklin tenga el backend base.
