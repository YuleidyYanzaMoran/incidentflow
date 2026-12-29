# Registro de defectos — IncidentFlow

Responsable del registro: Katherine. Un defecto se cierra solo tras reejecutar el caso que lo detectó.

## DEF-01 — Severidad Alta — Estado: Abierto

- **Descripción:** La rama main no contiene el sistema real: en main, backend/ y frontend/ solo tienen .gitkeep y lo que se levanta es el esqueleto (skeleton/). El sistema real está en develop (backend .NET con controladores de autenticación e incidencias y frontend Next.js), que va 10 commits adelante de main. Si la demostración o la entrega se hace desde main, se mostraría el esqueleto y no IncidentFlow.
- **Pasos para reproducir:** 1) Abrir el repositorio en main y entrar a backend/ y frontend/. 2) Cambiar a la rama develop y repetir. 3) Comparar el aviso de commits entre ramas.
- **Resultado esperado:** main refleja la versión final del sistema, igual que develop tras la integración.
- **Resultado obtenido:** main sin código del sistema; develop con backend y frontend reales (revisión del 28/12/2026).
- **Acción correctiva:** El equipo integra develop en main mediante Pull Request antes de la defensa y verifica que la demostración levanta el sistema real; Katherine reejecuta /health y el listado tras la integración.

## DEF-02 — Severidad Alta — Estado: Abierto

- **Descripción:** La suite de pruebas automatizadas de Marco existe y pasa, pero todavía no está en develop: está en su Pull Request #36 «test(PB-14,PB-20,PB-24): pruebas automatizadas de IncidentFlow» (rama feature/PB-20-pruebas-automatizadas), con 20 pruebas (12 unitarias, 5 de integración y 3 orientadas a objetos) y el check «4 · Pruebas automatizadas» del pipeline en verde. Por eso tests/ sigue conteniendo solo .gitkeep en develop. Katherine revisó la suite el 28/12/2026 y registró en la matriz 12 de sus 16 casos como aprobados; quedan pendientes CP-U07, CP-I03, CP-I05 y CP-O03 por no tener prueba que los cubra tal como fueron diseñados, y el porcentaje de cobertura aún no ha sido reportado.
- **Pasos para reproducir:** 1) Abrir tests/ en la rama develop: solo .gitkeep. 2) Abrir el PR #36 de Marco260104, revisar sus 7 archivos de pruebas y el check de pruebas automatizadas en verde.
- **Resultado esperado:** Suite automatizada fusionada en develop, ejecutada por test.sh y por el pipeline, con cobertura de la lógica de negocio reportada.
- **Resultado obtenido:** tests/ vacío en develop; suite de 20 pruebas presente y en verde en el PR #36 sin fusionar (revisión del 28/12/2026).
- **Acción correctiva:** El equipo revisa y fusiona el PR #36 en develop; Marco reporta el porcentaje de cobertura (pendiente) y completa o ajusta los casos CP-U07, CP-I03, CP-I05 y CP-O03.

## DEF-03 — Severidad Media — Estado: Resuelto localmente

- **Descripción:** Ambiente y acceso para ejecutar: resuelto localmente. El 28/12/2026 se levantó el backend de develop (commit 204fa90) con PostgreSQL local en ambiente TEST para ejecutar CP-S01 a CP-S06 y CP-N01 a CP-N06 vía API, y el 29/12/2026 se levantó el ambiente TEST completo con Docker (https://localhost:9443, Nginx HTTPS) en la PC de Katherine para la corrida oficial de JMeter, con un usuario de prueba creado localmente. Queda pendiente que el equipo documente un usuario de prueba semilla con clave conocida para repetir la ejecución sin crear usuarios a mano.
- **Pasos para reproducir:** 1) Levantar backend + PostgreSQL en TEST. 2) Comprobar GET /health. 3) Registrar usuarios de prueba e iniciar sesión en POST /api/auth/login.
- **Resultado esperado:** Ambiente de ejecución y usuario de prueba documentados para Katherine.
- **Resultado obtenido:** Casos ejecutados el 28/12/2026 (12/12 aprobados) y corrida oficial de JMeter el 29/12/2026 en TEST con Docker; usuario de prueba del equipo aún sin documentar.
- **Acción correctiva:** Franklin o Yuleidy documentan un usuario de prueba semilla del equipo para TEST; la corrida de JMeter ya se ejecutó el 29/12/2026.

## DEF-04 — Severidad Media — Estado: Abierto

- **Descripción:** El acceso no funciona con token Bearer: la API ignora la cabecera Authorization y solo acepta el token en la cookie incidentflow_acceso (ConfiguracionJwt.LeerCookie). Además, el registro no pide contraseña: envía una clave temporal por correo, así que sin SMTP configurado nadie puede iniciar sesión por primera vez (el propio backend lo advierte en el log para el superadministrador). El .jmx original de Katherine usaba Bearer y tuvo que corregirse a cookie de sesión.
- **Pasos para reproducir:** 1) Iniciar sesión y repetir GET /api/incidencias con Authorization: Bearer <token>: responde 401. 2) Repetir con la cookie incidentflow_acceso: responde 200. 3) Registrarse sin SMTP y buscar la clave temporal: no llega.
- **Resultado esperado:** Acceso documentado para pruebas: cookie de sesión o Bearer, y una vía de primer ingreso sin depender del correo en TEST.
- **Resultado obtenido:** Bearer rechazado (401); cookie aceptada (200); sin SMTP no hay clave temporal (ejecución del 28/12/2026).
- **Acción correctiva:** Documentar en el README que la sesión va por cookie y cómo obtenerla para JMeter; en TEST, configurar SMTP o un usuario semilla con clave conocida del equipo. El .jmx ya quedó corregido a la variable COOKIE_SESION.

## DEF-05 — Severidad Baja — Estado: Abierto

- **Descripción:** La plantilla de permisos no permite que un usuario común complete el flujo de una incidencia: el rol usuario puede crear y editar las suyas, pero no asignar responsable, no cambiar estados y no ver el panel de indicadores; el técnico cambia estados y ve el panel, pero tampoco asigna. Solo el administrador asigna. El caso CP-S03 (actualizar, asignar y cambiar estado) no se puede ejecutar con un solo operador común.
- **Pasos para reproducir:** 1) Iniciar sesión como usuario y revisar sus permisos en el perfil. 2) Intentar asignar y cambiar el estado de una incidencia propia. 3) Repetir como técnico y como administrador.
- **Resultado esperado:** Confirmar si es el comportamiento buscado; si el operador debe gestionar sus incidencias, darle asignación y cambio de estado sobre las propias.
- **Resultado obtenido:** Usuario: incidencias LEA, estados solo lectura, sin asignación ni panel. Técnico: estados LA y panel, sin asignación. Administrador: todo (ejecución del 28/12/2026).
- **Acción correctiva:** El equipo confirma la plantilla de permisos deseada; mientras tanto CP-S03 se ejecutó como administrador y así quedó registrado en la evidencia.
