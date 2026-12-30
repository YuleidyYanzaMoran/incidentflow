# Pruebas de rendimiento con JMeter — IncidentFlow

Archivo: `incidentflow-rendimiento.jmx` (Apache JMeter 5.6.3).
Responsable: Katherine.

## Qué contiene
| Grupo | Usuarios | Duración | Estado inicial |
|---|---:|---:|---|
| Humo | 1 | 30 solicitudes | Desactivado |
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

## Ejecución oficial del 29/12/2026 (PC de Katherine, TEST con Docker)
La corrida oficial se ejecutó con Apache JMeter el 29 de diciembre de 2026 en la
PC de Katherine, contra el ambiente TEST levantado con Docker
(https://localhost:9443, Nginx con HTTPS y certificado autofirmado importado a
un truststore). Cada escenario consultó GET /api/incidencias con la cookie de
sesión de un usuario de prueba creado localmente, pausa de 1 s entre consultas
y rampa igual al número de usuarios; 3 minutos por nivel y 30 solicitudes en
humo. Resultados (evidencia: los cinco archivos .jtl de esta carpeta y el
reporte HTML reporte-carga20/):

| Prueba | Usuarios | Muestras | Media (ms) | p95 (ms) | Máximo (ms) | Throughput (req/s) | % errores |
|---|---:|---:|---:|---:|---:|---:|---:|
| Humo | 1 | 30 | 47.7 | 40 | 857 | 0.98 | 0 |
| Carga | 20 | 3329 | 12.9 | 18 | 434 | 18.69 | 0 |
| Estrés nivel 1 | 20 | 3336 | 13.4 | 22 | 457 | 18.65 | 0 |
| Estrés nivel 2 | 40 | 6679 | 6.4 | 7 | 254 | 37.33 | 0 |
| Estrés nivel 3 | 60 | 10010 | 6.5 | 8 | 241 | 55.94 | 0 |

RNF02 se cumple: en carga, con 20 usuarios durante 3 minutos, el p95 fue de
18 ms, muy por debajo de los 2000 ms exigidos, sin errores. No se observó
punto de degradación hasta 60 usuarios. Los 12 casos funcionales y negativos
de Katherine se habían ejecutado el 28/12/2026 vía API (12 aprobados; ver
docs/vv/resultados-ejecucion.md). Ese día la carga se midió además con un
equivalente en Python, porque en la máquina de ejecución de entonces las
lecturas TCP de Java se reseteaban y JMeter no lograba medir; esa medición
previa quedó confirmada por esta corrida oficial, cuyos números son los
vigentes.
