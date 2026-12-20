# Product Goal

> **Entregar IncidentFlow: una plataforma web que permita a TechSolutions registrar, asignar y dar seguimiento a incidencias tecnológicas con trazabilidad de cambios e indicadores de servicio, desplegada y verificada mediante un proceso automatizado de integración, pruebas y entrega continua.**

**Fecha límite de entrega:** 2 de enero de 2027.

## Por qué existe
TechSolutions gestiona hoy sus incidencias con correos y hojas de cálculo, lo que causa pérdida de información, duplicados, falta de responsables, retrasos y ausencia de indicadores de calidad del servicio.

## Cómo sabremos que lo logramos
1. Los 10 requerimientos funcionales (RF01–RF10) operan y cumplen las 6 reglas de negocio.
2. La aplicación corre con Docker Compose en ambientes DEV, TEST y PROD, con al menos dos servicios de aplicación diferenciados y persistencia de datos.
3. Cada push ejecuta un pipeline CI/CD que analiza, prueba, construye la imagen, valida Compose y verifica el despliegue.
4. El 95 % de las consultas responde en menos de 2 s con 20 usuarios concurrentes durante 3 min.
5. Existe `/health`, logs revisables y una recuperación demostrable ante un fallo controlado.
6. Cada requerimiento está relacionado con al menos un caso de prueba (trazabilidad).

## Quién entrega qué
| Integrante | Entregables principales |
|---|---|
| Yuleidy | Dockerfile, compose.yaml, setup.sh, run.sh, test.sh, workflow CI/CD, configuración de ambientes, evidencia de /health, logs y monitoreo |
| Franklin | Código frontend y backend, API REST, base de datos, autenticación, RF01–RF10, validaciones y README técnico |
| Marco | Pruebas unitarias, de integración y orientadas a objetos, reporte de cobertura y resultados de ejecución |
| Katherine | Plan de pruebas, matriz de casos, pruebas funcionales y negativas, archivo JMeter, reportes de rendimiento y registro de defectos |
