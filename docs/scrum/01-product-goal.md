# Product Goal

> **Entregar IncidentFlow: una plataforma web que permita a TechSolutions registrar, asignar y dar seguimiento a incidencias tecnológicas con trazabilidad de cambios e indicadores de servicio, desplegada y verificada mediante un proceso automatizado de integración, pruebas y entrega continua.**

## Por qué existe
TechSolutions gestiona hoy sus incidencias con correos y hojas de cálculo, lo que causa pérdida de información, duplicados, falta de responsables y ausencia de indicadores.

## Cómo sabremos que lo logramos
1. Los 10 requerimientos funcionales (RF01–RF10) operan y cumplen las 6 reglas de negocio.
2. La aplicación corre con Docker Compose en ambientes DEV, TEST y PROD.
3. Cada push ejecuta un pipeline CI/CD que analiza, prueba, construye, valida y verifica.
4. El 95 % de las consultas responde en < 2 s con 20 usuarios concurrentes durante 3 min.
5. Existe `/health`, logs y recuperación demostrable ante un fallo controlado.
6. Cada requerimiento está relacionado con al menos un caso de prueba.
