# Plan de Sprints

Entrega final: **2 de enero de 2027** (día de colchón, sin trabajo nuevo).

| Sprint | Fechas | Objetivo | Items |
|---|---|---|---|
| Sprint 0 — Preparación | 17 dic – 18 dic | Equipo organizado, repo creado y arquitectura acordada | PB-01 a PB-05 |
| Sprint 1 — Base funcional y contenedores | 19 dic – 23 dic | Registro, login e incidencias básicas corriendo en Docker Compose | PB-06 a PB-14 |
| Sprint 2 — Funcionalidad completa y CI/CD | 24 dic – 28 dic | RF05–RF08, pipeline ejecutable y `/health` | PB-15 a PB-20 |
| Sprint 3 — Calidad, monitoreo y entrega | 29 dic – 1 ene | RF09–RF10, pruebas de rendimiento, fallo controlado, informe y defensa | PB-21 a PB-28 |

## Quién trabaja en qué, por sprint
| Sprint | Yuleidy | Franklin | Marco | Katherine |
|---|---|---|---|---|
| 0 | PB-01, 02, 03, 04 | PB-04 | Acordar framework de pruebas (apoya PB-04) | PB-05 |
| 1 | PB-11, 12, 13 | PB-06, 07, 08, 09, 10 | PB-14 | Redactar casos de prueba a partir de RF01–RF04 |
| 2 | PB-17, 18, 19 | PB-15, 16, 19 | PB-20 | Redactar casos de RF05–RF08 y preparar JMeter |
| 3 | PB-23 | PB-21, 22 | PB-24 (parte OO) | PB-24 (parte sistema y negativas), 25, 26, 27 |
| 3 (todos) | PB-28 | PB-28 | PB-28 | PB-28 |

> Las filas de Katherine en los sprints 1 y 2 son trabajo preparatorio dentro de PB-05 y PB-24, para no concentrar todas las pruebas en el último sprint.

## Reparto de las pruebas
- **Marco:** unitarias, integración y orientadas a objetos; cobertura; resultados de ejecución.
- **Katherine:** plan, matriz de casos, funcionales y negativas, JMeter, rendimiento y defectos.
- **Yuleidy:** hace que las pruebas de ambos corran automáticamente con `test.sh` y en el pipeline.

## Ceremonias (adaptadas a sprints cortos)
| Ceremonia | Duración |
|---|---|
| Sprint Planning | 30 min al inicio de cada sprint |
| Daily Scrum | 10–15 min, todos los días |
| Sprint Review + Retrospectiva | 30 min al final de cada sprint |

## Disponibilidad
Acordar en el Planning del Sprint 0 quién trabaja el 24 y 25 de diciembre y el 31 de diciembre y 1 de enero.

## Recorte si hay retraso
Se negocia con el Product Owner, en este orden: PB-21 y PB-22 (RF09 y RF10), y después la parte de estrés de PB-25.

## Definition of Ready
Historia con criterio de aceptación, puntos estimados y responsable.

## Definition of Done
Ver [CONTRIBUTING.md](../../CONTRIBUTING.md).

## Burndown
Registrar al final de cada sprint:

| Sprint | Puntos planificados | Puntos completados |
|---|---|---|
| 0 | 17 | |
| 1 | 44 | |
| 2 | 32 | |
| 3 | 40 | |
