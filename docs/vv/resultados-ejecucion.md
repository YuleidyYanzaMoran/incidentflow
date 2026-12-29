# Resultados de ejecución — Parte de Katherine (V&V)

Fecha: 28 de diciembre de 2026. Responsable: Katherine.

## Ambiente de ejecución
Ambiente TEST local: backend ASP.NET Core de la rama develop (commit 204fa90)
levantado directamente (sin Docker) contra PostgreSQL 16 local, con las
migraciones y la carga inicial del propio sistema (roles, módulos y
superadministrador). `GET /health` respondió 200 con estado ok. Las pruebas se
ejecutaron vía API (sin frontend), con usuarios de prueba creados para esta
ejecución con roles usuario, técnico y administrador. Sin SMTP local, la clave
temporal de registro no llega por correo, así que a esos usuarios se les fijó
una clave conocida directamente en la base de datos local de prueba (ver
DEF-04). La sesión de la API viaja en la cookie `incidentflow_acceso`; la
cabecera Authorization se ignora.

## Casos funcionales y negativos: 12 de 12 aprobados
| Caso | Requerimiento | Objetivo | Estado | Resultado obtenido |
|---|---|---|---|---|
| CP-S01 | RF01, RF02 | Validar el flujo web de registro, inicio y cierre de sesión. | Aprobado | Ejecutado el 28/12/2026 en ambiente TEST local vía API. Registro 200, login 200, perfil 200; tras cerrar sesión el refresco responde 401 y sin cookie el perfil exige sesión (401). Sin SMTP local la clave temporal no llega por correo: se fijó una clave conocida en la BD local de prueba (ver DEF-04). |
| CP-S02 | RF03, RF04 | Registrar una incidencia desde la interfaz y verla en el listado. | Aprobado | Ejecutado el 28/12/2026 en ambiente TEST local vía API. Creación 201 con estado pendiente; la incidencia aparece en el listado del creador. |
| CP-S03 | RF05, RF06, RF07 | Actualizar una incidencia, asignar responsable y cambiar su estado. | Aprobado | Ejecutado el 28/12/2026 en ambiente TEST local vía API. Edición, asignación al técnico y cambio a en_proceso con 200; el detalle muestra descripción, responsable y estado actualizados. Ejecutado como administrador: el rol usuario no puede asignar ni cambiar estado y el técnico no puede asignar (ver DEF-05). |
| CP-S04 | RF08 | Buscar y filtrar incidencias por prioridad, estado y responsable. | Aprobado | Ejecutado el 28/12/2026 en ambiente TEST local vía API. Filtros por prioridad alta, estado pendiente, responsable, texto «VPN» y combinado alta+pendiente devuelven solo lo que cumple el criterio; sin filtros vuelve el listado completo. |
| CP-S05 | RF09, RF10 | Comprobar el historial de cambios y el panel de indicadores. | Aprobado | Ejecutado el 28/12/2026 en ambiente TEST local vía API. El historial registra creación, asignación y cambio de estado con usuario y fecha; el panel suma una incidencia en proceso tras el cambio. |
| CP-S06 | RF04 | Consultar una incidencia inexistente. | Aprobado | Ejecutado el 28/12/2026 en ambiente TEST local vía API. Detalle con identificador inexistente y con 999999 responden 404 con mensaje claro, sin error interno. |
| CP-N01 | RF03, RN1 | Intentar registrar una incidencia sin título desde la interfaz y la API. | Aprobado | Ejecutado el 28/12/2026 en ambiente TEST local vía API. Título vacío y título de solo espacios rechazados con 400 (título obligatorio); el total de incidencias no cambió. |
| CP-N02 | RF03, RN2 | Intentar registrar una prioridad no permitida y probar el título mínimo. | Aprobado | Ejecutado el 28/12/2026 en ambiente TEST local vía API. Prioridad «urgentísima» rechazada con 400; título de un carácter con prioridad baja aceptado con 201. |
| CP-N03 | RF02 | Intentar iniciar sesión con credenciales incorrectas. | Aprobado | Ejecutado el 28/12/2026 en ambiente TEST local vía API. Contraseña incorrecta y correo no registrado responden 401 con el mismo mensaje genérico, sin revelar si el correo existe. |
| CP-N04 | RN5 | Intentar registrar una fecha de resolución anterior a la de registro. | Aprobado | Ejecutado el 28/12/2026 en ambiente TEST local vía API. Resolver con fecha anterior al registro se rechaza con 400; resolver con la misma fecha de registro (límite) se acepta con 200. |
| CP-N05 | RF06, RN4 | Intentar asignar una incidencia a un usuario no registrado. | Aprobado | Ejecutado el 28/12/2026 en ambiente TEST local vía API. Asignar a un identificador inexistente se rechaza y el responsable sigue vacío en el detalle. |
| CP-N06 | RN3, RN6 | Intentar modificar una incidencia cerrada y eliminar sin permisos. | Aprobado | Ejecutado el 28/12/2026 en ambiente TEST local vía API. Editar la incidencia cerrada sin reabrir se rechaza; eliminar como usuario sin permisos administrativos responde 403 y la incidencia sigue existiendo. |

Evidencia por caso (petición, código HTTP y respuesta resumida, sin cookies ni
contraseñas) en `docs/vv/evidencias/CP-S01.json` a `CP-N06.json`.
Los 16 casos de Marco (unitarias, integración y orientadas a objetos) no se
ejecutaron aquí: su suite está en el PR #36, aún sin fusionar a develop
(DEF-02), y se registrarán cuando se fusione.

## Rendimiento (carga y estrés)
JMeter 5.6.3 se instaló, pero en la máquina de ejecución las lecturas TCP de
Java se reseteaban (Connection reset incluso contra /health), así que JMeter
no pudo medir. La medición se hizo con un equivalente en Python con los mismos
parámetros del .jmx: GET /api/incidencias con cookie de sesión, pausa de 1 s
entre consultas, rampa igual al número de usuarios y 3 minutos por nivel
(humo: 1 usuario, 30 s). **Estos números no son de JMeter**; la corrida oficial
con el .jmx ya corregido a cookie de sesión queda pendiente en el ambiente del
equipo.

| Prueba | Usuarios | Muestras | Media (ms) | p95 (ms) | Máximo (ms) | Throughput (req/s) | % errores | p95 < 2000 ms |
|---|---:|---:|---:|---:|---:|---:|---:|---|
| Humo | 1 | 30 | 9.6 | 53.3 | 56.5 | 0.99 | 0.0 | Sí |
| Carga | 20 | 3410 | 4.7 | 10.1 | 116.5 | 18.86 | 0.0 | Sí |
| Estrés nivel 1 | 20 | 3410 | 4.3 | 7.8 | 57.8 | 18.86 | 0.0 | Sí |
| Estrés nivel 2 | 40 | 6420 | 4.0 | 7.8 | 125.7 | 35.53 | 0.0 | Sí |
| Estrés nivel 3 | 60 | 9030 | 3.7 | 9.1 | 73.0 | 49.99 | 0.0 | Sí |

Interpretación: con 20 usuarios el p95 queda muy por debajo de los 2000 ms de
RNF02 y no aparecen errores; el throughput crece con los usuarios porque cada
uno consulta una vez por segundo. No se observó punto de degradación hasta 60
usuarios en este ambiente local (backend y base en la misma máquina, sin
Nginx ni HTTPS): el resultado oficial debe confirmarse con JMeter contra el
ambiente TEST del equipo con Docker.

## Defectos
DEF-01 (main sin el sistema) y DEF-02 (suite de Marco en el PR #36 sin
fusionar) siguen abiertos. DEF-03 quedó resuelto localmente para esta
ejecución. Nuevos: DEF-04 (sesión solo por cookie y clave temporal solo por
correo) y DEF-05 (el rol usuario no puede asignar ni cambiar estados). Detalle
en `registro-defectos.md`.
