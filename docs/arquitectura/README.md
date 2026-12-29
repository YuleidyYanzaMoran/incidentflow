# Arquitectura de IncidentFlow

| Documento | Contenido |
|---|---|
| [arquitectura.md](arquitectura.md) | Diagrama, componentes, justificación, ambientes, verificación y riesgos |
| [acuerdo-tecnologico.md](acuerdo-tecnologico.md) | Tecnologías acordadas y su justificación |

Resumen: Nginx (HTTPS) como único punto de entrada; frontend Next.js; backend .NET 11 (monolito modular, API REST); PostgreSQL con una base operacional y otra de auditoría; todo en contenedores con Docker Compose.
