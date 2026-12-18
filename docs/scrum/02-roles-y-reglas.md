# Roles Scrum y reglas del equipo

## Metodología elegida: Scrum
**Justificación:** el alcance (RF01–RF10) es conocido pero se construye en capas que dependen unas de otras (aplicación → contenedores → pipeline → monitoreo → pruebas). Scrum permite entregar incrementos funcionales cada sprint, inspeccionar el avance con reuniones cortas y ajustar el backlog. Con 4 integrantes y un plazo corto, sprints breves dan evidencia verificable y detectan bloqueos pronto. Kanban se descartó porque no impone cadencia ni objetivos de sprint, y la rúbrica pide planificación y seguimiento con evidencias.

## Roles
| Rol Scrum | Integrante | Responsabilidad |
|---|---|---|
| Product Owner | Katherine | Prioriza el backlog, define criterios de aceptación, acepta o rechaza incrementos. |
| Scrum Master | Yuleidy | Facilita las ceremonias, elimina bloqueos, mantiene el tablero y las actas. |
| Developers | Franklin, Marco, Yuleidy, Katherine | Construyen el incremento. Auto-organizados. |

## Roles técnicos (según el reparto del grupo)
| Integrante | Área |
|---|---|
| Yuleidy | DevOps e infraestructura: arquitectura, ambientes, scripts, Docker, CI/CD, `/health`, monitoreo |
| Franklin | Aplicación: frontend, backend, base de datos, API REST |
| Marco | V&V: plan de pruebas, casos, pytest, JMeter, defectos |
| Katherine | V&V: plan de pruebas, JMeter y defectos |

> Nota: Scrum Master y Product Owner son roles de facilitación, no jerarquía. Todos participan en la defensa.

## Ceremonias
| Ceremonia | Frecuencia | Duración | Evidencia |
|---|---|---|---|
| Sprint Planning | Inicio de sprint | 45–60 min | Acta + Sprint Backlog |
| Daily Scrum | 3 veces/semana (o diaria) | 15 min | Registro breve (qué hice / haré / bloqueos) |
| Sprint Review | Fin de sprint | 30 min | Acta + captura del incremento |
| Sprint Retrospective | Fin de sprint | 30 min | Acta con acuerdos |

Actas en `docs/scrum/actas/` (usar `plantilla-acta.md`).

## Herramientas
- Repositorio y Issues: GitHub
- Tablero: GitHub Projects (columnas: Backlog · Sprint Backlog · En progreso · En revisión · Hecho)
- Comunicación: [WhatsApp/Teams/Discord]
