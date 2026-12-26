# Cómo se conectan las pruebas con el pipeline

Guía para Marco (pruebas de código) y Katherine (plan, casos, rendimiento y defectos). El pipeline y los scripts ya están preparados: solo hay que dejar los archivos en el lugar correcto.

## Pruebas unitarias, de integración y orientadas a objetos (Marco)
1. Crear el proyecto de pruebas **fuera de `backend/`**, por ejemplo `tests/IncidentFlow.Domain.Tests/IncidentFlow.Domain.Tests.csproj`.
   - **El nombre del `.csproj` debe contener "Tests"**: así lo encuentran `scripts/test.sh` y el pipeline.
   - Paquetes habituales: `xunit`, `Microsoft.NET.Test.Sdk`, `coverlet.collector` (cobertura) y `Moq` (dependencias simuladas).
   - Referenciar los proyectos de `backend/src/` que se prueban (por ejemplo `IncidentFlow.Domain` y `IncidentFlow.Application`).
2. Ejecutar localmente: `./scripts/test.sh --unit`.
3. Resultados: `reports/tests/*.trx` y, con cobertura, `coverage.cobertura.xml`. El pipeline los guarda como artefacto `reports-tests` y muestra la cobertura de líneas en el resumen de la ejecución.
4. Sugerencia de carpetas: `tests/unit`, `tests/integration`, `tests/oo` y `tests/system`.

Cuando exista al menos un proyecto de pruebas se cambia `test.sh --unit` por `test.sh --unit --strict` en `.github/workflows/ci-cd.yml`, para que el pipeline falle si desaparecen las pruebas.

## Pruebas de integración con contenedores
Levantan el ambiente TEST: `./scripts/run.sh test` (HTTPS en `https://localhost:9443`) y se apagan con `./scripts/run.sh test --down --clean`. Las pruebas de humo de `test.sh --smoke` ya comprueban `/health` y la página principal.

## Rendimiento con JMeter (Katherine)
- Guardar el plan en `tests/performance/` (`.jmx`). Cargas del enunciado: 20 usuarios durante 3 minutos (carga) y 20, 40 y 60 usuarios (estrés), sobre el listado de incidencias.
- Ejecución sin interfaz, desde la carpeta del repositorio:
  ```bash
  jmeter -n -t tests/performance/carga.jmx -l reports/jmeter/carga.jtl -e -o reports/jmeter/carga-html
  ```
- URL base: `https://localhost:8443` (DEV) o `https://localhost:443` (PROD). El certificado es autofirmado.
- El listado de incidencias exige sesión por cookie y las peticiones que modifican datos exigen un origen válido (`ProteccionOrigen`, ver `docs/arquitectura/arquitectura.md`): el plan debe iniciar sesión primero y enviar la cabecera `Origin` del sitio. Pedir a Franklin un usuario de pruebas.
- `reports/` no se sube a Git: copiar los resultados y gráficos a `docs/evidencias/rendimiento/`.
- Documentar el entorno (equipo, memoria, versión de Docker) y justificar si 20 usuarios es representativo.

## Documentos de V&V
Ubicación sugerida dentro de `docs/pruebas/`: `plan-de-pruebas.md`, `casos-de-prueba.md` (mínimo 25, con trazabilidad a RF y RNF), `registro-de-defectos.md` y `validacion-funcional.md`. Las capturas y reportes, en `docs/evidencias/pruebas/`.

## Qué automatiza el pipeline sobre las pruebas
| Etapa | Qué ejecuta |
|---|---|
| Análisis estático | Compila los proyectos de `backend/` y `tests/` |
| Pruebas automatizadas | `test.sh --unit` (xUnit + cobertura) y `test.sh --smoke` (contenedores) |
| Reporte | Resumen de la ejecución con la cobertura y los artefactos descargables |
