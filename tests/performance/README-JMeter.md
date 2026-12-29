# Pruebas de rendimiento con JMeter — IncidentFlow

Archivo: `incidentflow-rendimiento.jmx` (Apache JMeter 5.6.3).
Responsable: Katherine.

## Qué contiene
| Grupo | Usuarios | Duración | Estado inicial |
|---|---:|---:|---|
| Carga | 20 | 3 minutos | Activado |
| Estrés nivel 1 | 20 | 3 minutos | Desactivado |
| Estrés nivel 2 | 40 | 3 minutos | Desactivado |
| Estrés nivel 3 | 60 | 3 minutos | Desactivado |

Cada usuario consulta el listado de incidencias (GET) con una pausa de 1 segundo
entre consultas, para simular uso real y no un ataque. Ramp-up: 20 segundos.
Listeners: Summary Report y Aggregate Report. El View Results Tree viene
desactivado: actívalo solo para depurar con 1 usuario, porque en carga consume
mucha memoria.

## Antes de ejecutar (obligatorio)
1. Levantar el ambiente TEST con Docker Compose y comprobar `/health` en 200.
2. La ruta del listado ya está confirmada en el código de develop: GET /api/incidencias (requiere autorización). Confirmar con Franklin o Yuleidy el ambiente a usar y un usuario de prueba.
3. La API ignora la cabecera Authorization: la sesión viaja en la cookie
   `incidentflow_acceso` (ver DEF-04). Iniciar sesión con el usuario de prueba en
   POST /api/auth/login, copiar esa cookie y pegarla en la variable COOKIE_SESION
   con el formato `incidentflow_acceso=<valor>`. En «Variables» ajustar también
   PROTOCOLO, HOST y PUERTO (8443 en DEV, 9443 en TEST) y dejar RUTA_LISTADO en
   /api/incidencias. Sin la cookie, el listado responderá 401. La cookie de acceso
   vence a los 15 minutos por defecto: iniciar sesión justo antes de cada corrida.
4. El certificado HTTPS es autofirmado: si JMeter rechaza la conexión, importar
   el certificado del ambiente en un truststore o pedir a Yuleidy la forma
   acordada de aceptarlo en TEST. No medir contra producción.

## Orden de ejecución
1. Prueba de humo: 1 usuario, View Results Tree activado, comprobar un 200.
2. Carga: dejar activado solo el grupo de carga y ejecutar 3 minutos.
3. Estrés: desactivar carga y activar un solo nivel por corrida (20, luego 40,
   luego 60), esperando a que el sistema se recupere entre niveles.
4. Guardar en cada corrida el Aggregate Report (captura o CSV) y anotar en la
   hoja JMeter_resultados: muestras, media, p95 (columna «95% Line»), máximo,
   throughput y porcentaje de errores.

## Cómo se interpreta
- Carga cumple RNF02 si el p95 es menor que 2000 ms con 20 usuarios.
- El punto de degradación es el nivel donde el p95 crece de forma marcada o
  aparecen errores; se reporta aunque el sistema no soporte los 60 usuarios:
  el enunciado evalúa la ejecución e interpretación, no aguantar carga infinita.
- Si hay errores 401/403, el problema es la cookie de sesión, no el rendimiento:
  corregir y repetir la corrida; no reportar esa corrida como resultado.

## Ejecución del 28/12/2026 (ambiente TEST local)
Los 12 casos funcionales y negativos de Katherine se ejecutaron vía API contra el
backend de develop con PostgreSQL local (12 aprobados; ver
`docs/vv/resultados-ejecucion.md`). La medición de carga y estrés se hizo con un
equivalente en Python con los mismos parámetros de este .jmx (usuarios, rampa,
3 minutos, pausa de 1 s), porque en la máquina de ejecución las lecturas TCP de
Java se reseteaban y JMeter no lograba medir. Esos números no son de JMeter:
la corrida oficial con JMeter queda pendiente en el ambiente del equipo, con
este mismo archivo ya corregido a cookie de sesión.
