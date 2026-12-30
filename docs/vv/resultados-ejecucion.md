# Resultados de ejecución — Parte de Katherine (V&V)

Casos ejecutados el 28 de diciembre de 2026; corrida oficial de JMeter el 29 de diciembre de 2026. Responsable: Katherine.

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
| CP-U01 | RF03 | Validar el registro de una incidencia válida. | Aprobado | Revisado el 28/12/2026 en la suite de Marco (PR #36): la creación válida se verifica en RegistrarApi_PersisteIncidenciaYCreacion (crea con prioridad alta, persiste y aparece en el listado) y la construcción del objeto en PrioridadesValidas y ActualizarRegistraCambios. Pasó en el pipeline del PR #36 (check «4 · Pruebas automatizadas» en verde). Cobertura: pendiente, Marco debe reportar el porcentaje. |
| CP-U02 | RF03, RN1 | Rechazar una incidencia sin título. | Aprobado | Revisado el 28/12/2026 en la suite de Marco (PR #36): TituloObligatorio verifica que un título de solo espacios se rechaza con el error TITULO_OBLIGATORIO. Pasó en el pipeline del PR #36 (check «4 · Pruebas automatizadas» en verde). Cobertura: pendiente, Marco debe reportar el porcentaje. |
| CP-U03 | RF03, RN2 | Aceptar las prioridades permitidas. | Aprobado | Revisado el 28/12/2026 en la suite de Marco (PR #36): PrioridadesValidas crea una incidencia por cada prioridad del catálogo y verifica que se conserva; PrioridadFueraDelCatalogo rechaza una prioridad fuera del catálogo (PRIORIDAD_INVALIDA). Pasó en el pipeline del PR #36 (check «4 · Pruebas automatizadas» en verde). Cobertura: pendiente, Marco debe reportar el porcentaje. |
| CP-U04 | RF07 | Validar las transiciones de estado permitidas. | Aprobado | Revisado el 28/12/2026 en la suite de Marco (PR #36): la secuencia pendiente → en proceso → resuelta → cerrada se aplica completa en CerradaNoAdmiteEdicion y en Incidencia_EstadosYCierreConReapertura. Pasó en el pipeline del PR #36 (check «4 · Pruebas automatizadas» en verde). Cobertura: pendiente, Marco debe reportar el porcentaje. |
| CP-U05 | RF05, RN3 | Impedir modificar una incidencia cerrada sin reabrirla. | Aprobado | Revisado el 28/12/2026 en la suite de Marco (PR #36): CerradaNoAdmiteEdicion verifica el rechazo INCIDENCIA_CERRADA al editar sin reabrir, e Incidencia_EstadosYCierreConReapertura verifica que tras reabrir la modificación se acepta. Pasó en el pipeline del PR #36 (check «4 · Pruebas automatizadas» en verde). Cobertura: pendiente, Marco debe reportar el porcentaje. |
| CP-U06 | RF06, RN4 | Asignar una incidencia solo a un usuario registrado. | Aprobado | Revisado el 28/12/2026 en la suite de Marco (PR #36): AsignarApi_RechazaUsuarioNoRegistrado verifica el rechazo RESPONSABLE_INVALIDO y que el responsable no cambia; UsuarioInactivoNoPuedeSerResponsable e IncidenciaUsuarioRol_AsignacionRequiereRolHabilitado cubren la asignación válida solo a usuario habilitado. Pasó en el pipeline del PR #36 (check «4 · Pruebas automatizadas» en verde). Cobertura: pendiente, Marco debe reportar el porcentaje. |
| CP-U08 | RF03, RN5 | Validar la fecha de resolución frente a la de registro (valor límite). | Aprobado | Revisado el 28/12/2026 en la suite de Marco (PR #36): FechaResolucionAnteriorAlRegistro rechaza resolver un minuto antes del registro (FECHA_RESOLUCION_INVALIDA) y en CerradaNoAdmiteEdicion resolver en la misma fecha de registro se acepta (valor límite). Pasó en el pipeline del PR #36 (check «4 · Pruebas automatizadas» en verde). Cobertura: pendiente, Marco debe reportar el porcentaje. |
| CP-I01 | RF03, RF04 | Comprobar la persistencia backend–base de datos. | Aprobado | Revisado el 28/12/2026 en la suite de Marco (PR #36): RegistrarApi_PersisteIncidenciaYCreacion crea la incidencia por la API contra PostgreSQL real (Testcontainers) y verifica que quedó persistida en la base, en el detalle y en el listado. El reinicio del backend del procedimiento diseñado no se probó. Pasó en el pipeline del PR #36 (check «4 · Pruebas automatizadas» en verde). Cobertura: pendiente, Marco debe reportar el porcentaje. |
| CP-I02 | RF03, RF04 | Comprobar la interacción API–lógica de negocio. | Aprobado | Revisado el 28/12/2026 en la suite de Marco (PR #36): RegistrarApi_PersisteIncidenciaYCreacion verifica respuesta de creación (CreatedAtActionResult), prioridad conservada, detalle y listado con la incidencia creada. Pasó en el pipeline del PR #36 (check «4 · Pruebas automatizadas» en verde). Cobertura: pendiente, Marco debe reportar el porcentaje. |
| CP-I04 | RN6 | Comprobar la autorización para eliminar incidencias. | Aprobado | Revisado el 28/12/2026 en la suite de Marco (PR #36): EliminarApi_ExigeAdminYAplicaBorradoLogico verifica el rechazo sin permisos de administrador y la eliminación lógica como administrador; SoloAdministradorElimina lo cubre también a nivel unitario. Pasó en el pipeline del PR #36 (check «4 · Pruebas automatizadas» en verde). Cobertura: pendiente, Marco debe reportar el porcentaje. |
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
| CP-O01 | RF07, RNF05 | Probar métodos y estados del objeto Incidencia. | Aprobado | Revisado el 28/12/2026 en la suite de Marco (PR #36): Incidencia_EstadosYCierreConReapertura aplica las transiciones válidas del objeto, verifica el error al asignar sobre una cerrada y la reapertura con limpieza de la fecha de resolución. Pasó en el pipeline del PR #36 (check «4 · Pruebas automatizadas» en verde). Cobertura: pendiente, Marco debe reportar el porcentaje. |
| CP-O02 | RF06, RF09, RNF05 | Probar la interacción Usuario–GestorIncidencias–Incidencia. | Aprobado | Revisado el 28/12/2026 en la suite de Marco (PR #36): IncidenciaUsuarioRol_AsignacionRequiereRolHabilitado verifica la asignación al usuario con rol técnico e IncidenciaHistorial_ConservaValoresDeCambio verifica el historial con campo, valor anterior y valor nuevo. Pasó en el pipeline del PR #36 (check «4 · Pruebas automatizadas» en verde). Cobertura: pendiente, Marco debe reportar el porcentaje. |

Evidencia por caso (petición, código HTTP y respuesta resumida, sin cookies ni
contraseñas) en `docs/vv/evidencias/CP-S01.json` a `CP-N06.json`.
## Casos de Marco revisados por Katherine: 12 de 16 aprobados
Katherine revisó la suite de Marco en su PR #36 (rama
`feature/PB-20-pruebas-automatizadas`, aún sin fusionar a develop, DEF-02):
20 pruebas en total —12 unitarias, 5 de integración y 3 orientadas a objetos—
y el check «4 · Pruebas automatizadas» del pipeline en verde. Mapeo de cada
caso diseñado a la prueba real que lo cubre:

| Caso | Prueba de Marco que lo cubre | Estado |
|---|---|---|
| CP-U01 | RegistrarApi_PersisteIncidenciaYCreacion; PrioridadesValidas | Aprobado |
| CP-U02 | TituloObligatorio | Aprobado |
| CP-U03 | PrioridadesValidas; PrioridadFueraDelCatalogo | Aprobado |
| CP-U04 | CerradaNoAdmiteEdicion; Incidencia_EstadosYCierreConReapertura | Aprobado |
| CP-U05 | CerradaNoAdmiteEdicion; Incidencia_EstadosYCierreConReapertura | Aprobado |
| CP-U06 | AsignarApi_RechazaUsuarioNoRegistrado; UsuarioInactivoNoPuedeSerResponsable | Aprobado |
| CP-U07 | Sin prueba de indicadores del conjunto diseñado (solo total/abiertas con 1 incidencia) | Pendiente |
| CP-U08 | FechaResolucionAnteriorAlRegistro | Aprobado |
| CP-I01 | RegistrarApi_PersisteIncidenciaYCreacion (PostgreSQL real; sin reinicio) | Aprobado |
| CP-I02 | RegistrarApi_PersisteIncidenciaYCreacion | Aprobado |
| CP-I03 | AutenticacionTests con mocks; sin 401/200 ni hash en BD | Pendiente |
| CP-I04 | EliminarApi_ExigeAdminYAplicaBorradoLogico; SoloAdministradorElimina | Aprobado |
| CP-I05 | Sin prueba de contenedores, /health ni logs | Pendiente |
| CP-O01 | Incidencia_EstadosYCierreConReapertura | Aprobado |
| CP-O02 | IncidenciaUsuarioRol_AsignacionRequiereRolHabilitado; IncidenciaHistorial_ConservaValoresDeCambio | Aprobado |
| CP-O03 | Mocks en AutenticacionTests; sin excepción de BD al guardar | Pendiente |

Pruebas de Marco sin caso propio en la matriz, que refuerzan casos existentes:
PrioridadFueraDelCatalogo (CP-U03/CP-N02), ActualizarRegistraCambios (edición
e historial), SoloAdministradorElimina (CP-I04), las cuatro de
AutenticacionTests (registro, registro duplicado, login desconocido y cierre
de sesión; cobertura parcial de CP-I03), ActualizarApi_ModificaBaseYRegistraHistorial
y EstadoApi_PersisteResolucionYReapertura (estados, reapertura y panel básico).
Cobertura: pendiente, Marco debe reportar el porcentaje; no se inventa un
número. Falta fusionar el PR #36 a develop.

## Rendimiento (carga y estrés) con Apache JMeter
La corrida oficial se ejecutó con Apache JMeter el 29 de diciembre de 2026 en
la PC de Katherine, contra el ambiente TEST levantado con Docker
(https://localhost:9443, Nginx con HTTPS): GET /api/incidencias con cookie de
sesión, pausa de 1 s entre consultas, rampa igual al número de usuarios y
3 minutos por nivel (humo: 1 usuario, 30 solicitudes). Evidencia: los cinco
archivos .jtl y el reporte HTML de carga en tests/performance/.

| Prueba | Usuarios | Muestras | Media (ms) | p95 (ms) | Máximo (ms) | Throughput (req/s) | % errores | p95 < 2000 ms |
|---|---:|---:|---:|---:|---:|---:|---:|---|
| Humo | 1 | 30 | 47.7 | 40 | 857 | 0.98 | 0 | Sí |
| Carga | 20 | 3329 | 12.9 | 18 | 434 | 18.69 | 0 | Sí |
| Estrés nivel 1 | 20 | 3336 | 13.4 | 22 | 457 | 18.65 | 0 | Sí |
| Estrés nivel 2 | 40 | 6679 | 6.4 | 7 | 254 | 37.33 | 0 | Sí |
| Estrés nivel 3 | 60 | 10010 | 6.5 | 8 | 241 | 55.94 | 0 | Sí |

Interpretación: RNF02 se cumple. Con 20 usuarios durante 3 minutos el p95 fue
de 18 ms, muy por debajo de los 2000 ms exigidos, sin errores; el throughput
crece con los usuarios porque cada uno consulta una vez por segundo. No se
observó punto de degradación hasta 60 usuarios (p95 de 8 ms, 0 % de errores).
La medición previa del 28/12/2026 con un equivalente en Python (JMeter no
podía medir en aquella máquina porque las lecturas TCP de Java se reseteaban)
quedó confirmada por esta corrida oficial; los números vigentes son los de
JMeter de la tabla.

## Defectos
DEF-01 (main sin el sistema) y DEF-02 (suite de Marco en el PR #36 sin
fusionar, cobertura sin reportar y 4 casos sin cobertura) siguen abiertos. DEF-03 quedó resuelto localmente (TEST con Docker usado el 29/12/2026;
sigue faltando documentar un usuario de prueba semilla del equipo). Nuevos: DEF-04 (sesión solo por cookie y clave temporal solo por
correo) y DEF-05 (el rol usuario no puede asignar ni cambiar estados). Detalle
en `registro-defectos.md`.
