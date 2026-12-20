# IncidentFlow

Plataforma web de gestión de incidencias tecnológicas para TechSolutions.
Proyecto integrador: DevOps + Verificación y Validación de Software (8.º nivel, Ingeniería de Software).

## Equipo
| Integrante | Rol de proyecto | Rol Scrum |
|---|---|---|
| Yuleidy | DevOps e infraestructura | Scrum Master |
| Franklin | Backend / aplicación | Developer |
| Marco | Pruebas y V&V | Developer |
| Katherine | V&V: plan de pruebas, JMeter y defectos | Product Owner |

## Estructura
```
backend/     API REST y lógica de negocio
frontend/    Interfaz web
tests/       Pruebas automatizadas
scripts/     setup.sh, run.sh, test.sh
docker/      Dockerfiles y configuraciones por ambiente
.github/     Workflows CI/CD y plantillas de issues
docs/        Scrum, arquitectura, ambientes, evidencias e informe
```

## Cómo ejecutar (se completará en la Fase 3)
```bash
./scripts/setup.sh
./scripts/run.sh
./scripts/test.sh
```

## Documentación
- [Product Goal](docs/scrum/01-product-goal.md)
- [Roles y reglas del equipo](docs/scrum/02-roles-y-reglas.md)
- [Product Backlog](docs/scrum/03-product-backlog.md)
- [Plan de Sprints](docs/scrum/04-sprints.md)
- [Flujo de trabajo Git](CONTRIBUTING.md)
