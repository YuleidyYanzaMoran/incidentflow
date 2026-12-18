# Roles Scrum y reglas del equipo

## Metodología elegida: Scrum
**Justificación:** el alcance (RF01–RF10) es conocido, pero se construye en capas que dependen unas de otras (aplicación → contenedores → pipeline → monitoreo → pruebas). Scrum permite entregar incrementos funcionales en sprints cortos, inspeccionar el avance con reuniones breves y ajustar el backlog. Con 4 integrantes y 16 días hasta la entrega, los sprints cortos dan evidencia verificable y detectan bloqueos pronto. Kanban se descartó porque no impone cadencia ni objetivos de sprint, y la rúbrica pide planificación y seguimiento con evidencias.

## Roles Scrum
| Rol Scrum | Integrante | Responsabilidad |
|---|---|---|
| Product Owner | Katherine *(propuesto; confirmar en el Sprint Planning)* | Prioriza el backlog, define criterios de aceptación, acepta o rechaza incrementos. |
| Scrum Master | Yuleidy | Facilita las ceremonias, elimina bloqueos, mantiene el tablero y las actas. |
| Developers | Franklin, Marco, Yuleidy, Katherine | Construyen el incremento. Equipo auto-organizado. |

> Scrum Master y Product Owner son roles de facilitación, no de jerarquía. Todos participan en la defensa.

## Roles técnicos y entregables
| Integrante | Área | Entregables |
|---|---|---|
| Yuleidy | DevOps e infraestructura | Dockerfile, compose.yaml, setup.sh, run.sh, test.sh, workflow CI/CD, configuración de ambientes, evidencia de /health, logs y monitoreo |
| Franklin | Aplicación | Frontend, backend, API REST, base de datos, autenticación, RF01–RF10, validaciones y README técnico |
| Marco | V&V: pruebas de código | Pruebas unitarias, integración y orientadas a objetos; reporte de cobertura; resultados de ejecución |
| Katherine | V&V: planificación y pruebas de sistema | Plan de pruebas, matriz de casos, pruebas funcionales y negativas, JMeter, reportes de rendimiento y registro de defectos |

## Reparto del informe técnico
| Sección | Responsable |
|---|---|
| 1. Introducción | Katherine |
| 2. Descripción del problema | Marco |
| 3. Requerimientos | Franklin |
| 4. Arquitectura | Franklin |
| 5. Metodología de desarrollo | Yuleidy |
| 6. Infraestructura y ambientes | Yuleidy |
| 7. Automatización | Yuleidy |
| 8. CI/CD | Yuleidy |
| 9. Estrategia de V&V | Katherine |
| 10. Resultados de pruebas | Marco |
| 11. Verificación del despliegue | Marco |
| 12. Problemas encontrados | Todos (al menos 2 por persona) |
| 13. Conclusiones | Katherine |
| 14. Recomendaciones | Katherine |

## Dependencias entre integrantes
- **Franklin → Yuleidy:** el backend y el endpoint `/health` son la base para contenerizar y para el pipeline.
- **Marco y Katherine → Yuleidy:** las pruebas deben ejecutarse con `test.sh` y en el workflow de CI.
- **Yuleidy → Marco:** para la sección 11 (verificación del despliegue), Marco necesita la evidencia de `/health`, logs y el fallo controlado que prepara Yuleidy.
- **Katherine y Marco:** cada caso de prueba lleva identificador, requerimiento, objetivo, precondiciones, datos de entrada, procedimiento, resultado esperado, resultado obtenido y estado. Meta de cobertura: 80 % en la lógica de negocio (meta sugerida, no mínimo).

## Ceremonias (adaptadas a sprints cortos)
| Ceremonia | Frecuencia | Duración | Evidencia |
|---|---|---|---|
| Sprint Planning | Inicio de cada sprint | 30 min | Acta + Sprint Backlog |
| Daily Scrum | Todos los días (puede ser por mensaje) | 10–15 min | Registro breve: qué hice, qué haré, bloqueos |
| Sprint Review + Retrospectiva | Fin de cada sprint | 30 min | Acta + captura del incremento |

Las actas se guardan en `docs/scrum/actas/` usando `plantilla-acta.md`.

## Herramientas
- Repositorio e issues: GitHub (`YuleidyYanzaMoran/incidentflow`)
- Tablero: GitHub Projects "IncidentFlow Scrum" (Backlog · Sprint Backlog · En progreso · En revisión · Hecho)
- Flujo de ramas y Definition of Done: ver `CONTRIBUTING.md`
