# Product Backlog — IncidentFlow

Prioridad MoSCoW: **M** debe, **S** debería, **C** podría. Puntos: escala Fibonacci. Responsables: propuesta inicial, a validar en Sprint Planning.

| ID | Historia / Tarea | Req. | Prio | Pts | Sprint | Resp. |
|---|---|---|---|---|---|---|
| PB-01 | Crear repositorio GitHub y estructura de carpetas | N/A | M | 2 | 0 | Yuleidy |
| PB-02 | Definir roles Scrum y Product Goal | N/A | M | 2 | 0 | Yuleidy |
| PB-03 | Crear y priorizar Product Backlog y tablero | N/A | M | 3 | 0 | Yuleidy |
| PB-04 | Acordar tecnologías y documentar la arquitectura (diagrama) | N/A | M | 5 | 0 | Yuleidy, Franklin |
| PB-05 | Redactar plan de pruebas | N/A | M | 5 | 0 | Katherine |
| PB-06 | Registro de usuarios | RF01 | M | 3 | 1 | Franklin |
| PB-07 | Inicio y cierre de sesión (contraseñas con hash) | RF02, RNF03 | M | 5 | 1 | Franklin |
| PB-08 | Registro de incidencias | RF03 | M | 5 | 1 | Franklin |
| PB-09 | Consulta de incidencias | RF04 | M | 3 | 1 | Franklin |
| PB-10 | Implementar reglas de negocio 1 a 6 | Reglas de negocio | M | 5 | 1 | Franklin |
| PB-11 | Configurar ambientes DEV, TEST y PROD | RNF04 | M | 5 | 1 | Yuleidy |
| PB-12 | Scripts setup.sh, run.sh y test.sh | RNF06 | M | 5 | 1 | Yuleidy |
| PB-13 | Contenerización: Dockerfile y compose.yaml | RNF04 | M | 8 | 1 | Yuleidy |
| PB-14 | Pruebas unitarias iniciales (mínimo 8) | RNF06 | M | 5 | 1 | Marco |
| PB-15 | Gestión de incidencias: actualizar, asignar responsable y estados | RF05, RF06, RF07 | M | 8 | 2 | Franklin |
| PB-16 | Búsqueda y filtrado de incidencias | RF08 | M | 3 | 2 | Franklin |
| PB-17 | Workflow GitHub Actions: dependencias, análisis estático y pruebas | RNF06 | M | 5 | 2 | Yuleidy |
| PB-18 | Pipeline: build, validar Compose, despliegue demo, verificación y reporte | RNF06 | M | 8 | 2 | Yuleidy |
| PB-19 | Endpoint /health y logging estructurado | RNF08 | M | 3 | 2 | Franklin, Yuleidy |
| PB-20 | Pruebas de integración | N/A | M | 5 | 2 | Marco |
| PB-21 | Historial de cambios de incidencias | RF09 | S | 5 | 3 | Franklin |
| PB-22 | Panel de indicadores | RF10 | S | 5 | 3 | Franklin |
| PB-23 | Métricas básicas y prueba de fallo controlado con recuperación | RNF08 | M | 3 | 3 | Yuleidy |
| PB-24 | Pruebas de sistema, OO y valores límite (mínimo 25 casos) | N/A | M | 8 | 3 | Marco, Katherine |
| PB-25 | Pruebas de carga y estrés con JMeter | RNF02 | M | 5 | 3 | Katherine |
| PB-26 | Matriz de trazabilidad requerimientos y casos de prueba | RNF07 | M | 3 | 3 | Katherine |
| PB-27 | Registro de defectos y validación funcional | N/A | M | 3 | 3 | Katherine |
| PB-28 | Informe, evidencias y defensa (20 min) | N/A | M | 8 | 3 | Todos |

**Total: 28 historias, 133 puntos.**

## Carga por integrante
| Integrante | Historias (sin contar PB-28) | Puntos aprox. |
|---|---|---|
| Yuleidy | PB-01, 02, 03, 04, 11, 12, 13, 17, 18, 19, 23 | 49 |
| Franklin | PB-04, 06, 07, 08, 09, 10, 15, 16, 19, 21, 22 | 50 |
| Marco | PB-14, 20, 24 | 18 |
| Katherine | PB-05, 24, 25, 26, 27 | 24 |

Las historias compartidas (PB-04, PB-19, PB-24) se cuentan para cada responsable. PB-28 (informe, evidencias y defensa) es de los cuatro.

## Fuera del alcance (valor agregado)
- Despliegue 100 % automático (el enunciado lo considera opcional).

## Dependencias críticas
- PB-04 (tecnologías y arquitectura) bloquea PB-11, PB-12 y PB-13.
- PB-13 (Docker) bloquea PB-18 (pipeline) y PB-25 (JMeter sobre contenedores).
- PB-19 (`/health`) requiere que Franklin tenga un backend base.
- Recorte si hay retraso: PB-21 y PB-22 (RF09 y RF10) son lo primero a negociar con el Product Owner.
