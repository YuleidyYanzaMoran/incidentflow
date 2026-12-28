# Registro de defectos — IncidentFlow

Responsable del registro: Katherine. Un defecto se cierra solo tras reejecutar el caso que lo detectó.

## DEF-01 — Severidad Alta — Estado: Abierto

- **Descripción:** La rama main no contiene el sistema real: en main, backend/ y frontend/ solo tienen .gitkeep y lo que se levanta es el esqueleto (skeleton/). El sistema real está en develop (backend .NET con controladores de autenticación e incidencias y frontend Next.js), que va 10 commits adelante de main. Si la demostración o la entrega se hace desde main, se mostraría el esqueleto y no IncidentFlow.
- **Pasos para reproducir:** 1) Abrir el repositorio en main y entrar a backend/ y frontend/. 2) Cambiar a la rama develop y repetir. 3) Comparar el aviso de commits entre ramas.
- **Resultado esperado:** main refleja la versión final del sistema, igual que develop tras la integración.
- **Resultado obtenido:** main sin código del sistema; develop con backend y frontend reales (revisión del 28/12/2026).
- **Acción correctiva:** El equipo integra develop en main mediante Pull Request antes de la defensa y verifica que la demostración levanta el sistema real; Katherine reejecuta /health y el listado tras la integración.

## DEF-02 — Severidad Alta — Estado: Abierto

- **Descripción:** No hay pruebas automatizadas en el repositorio: tests/ solo contiene .gitkeep, también en develop. Faltan las 8 unitarias, 5 de integración y 3 orientadas a objetos, y el reporte de cobertura, aunque el workflow ci-cd.yml ya existe en develop y ejecuta dotnet test.
- **Pasos para reproducir:** 1) Abrir tests/ en la rama develop. 2) Buscar los proyectos de pruebas unitarias, integración y OO. 3) Revisar qué ejecuta el job de backend del workflow.
- **Resultado esperado:** Suite automatizada en el repositorio, ejecutada por test.sh y por el pipeline, con cobertura de la lógica de negocio.
- **Resultado obtenido:** Carpeta tests/ vacía en develop (revisión del 28/12/2026).
- **Acción correctiva:** Marco sube la suite según los casos CP-U01 a CP-U08, CP-I01 a CP-I05 y CP-O01 a CP-O03; Katherine registra resultados y cobertura en la matriz.

## DEF-03 — Severidad Media — Estado: Abierto

- **Descripción:** Para ejecutar las pruebas de sistema y JMeter falta acordar el ambiente y el acceso: la ruta del listado ya se confirmó en el código de develop (GET /api/incidencias, con autorización; login en POST /api/auth/login y salud en GET /health), pero no consta qué ambiente se usará (TEST local o demo), ni un usuario de prueba para obtener el token.
- **Pasos para reproducir:** 1) Revisar IncidenciasController y AuthController en develop. 2) Buscar en la documentación un usuario de prueba y la URL del ambiente de pruebas.
- **Resultado esperado:** Ambiente de ejecución y usuario de prueba documentados para Katherine.
- **Resultado obtenido:** Rutas confirmadas en el código; ambiente y usuario de prueba sin documentar (revisión del 28/12/2026).
- **Acción correctiva:** Franklin o Yuleidy confirman ambiente y usuario de prueba; Katherine obtiene el token con POST /api/auth/login, lo pega en la variable TOKEN del .jmx y ejecuta CP-S01 a CP-S06, CP-N01 a CP-N06 y JMeter.
