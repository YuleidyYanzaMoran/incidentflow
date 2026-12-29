# Plan de pruebas — IncidentFlow

Responsable de V&V: Katherine (plan, matriz, funcionales, negativas, JMeter y defectos).
Marco: unitarias, integración, orientadas a objetos y cobertura. Yuleidy: ejecución
automática en `test.sh` y en el pipeline. Franklin: corrección de defectos del sistema.

## 1. Objetivos de las pruebas
- Verificar que IncidentFlow cumple RF01–RF10 y las seis reglas de negocio.
- Comprobar los requerimientos no funcionales verificables: rendimiento (RNF02),
  contraseñas con hash (RNF03), portabilidad con Docker (RNF04), automatización
  en CI (RNF06), trazabilidad (RNF07) y monitoreo con `/health` y logs (RNF08).
- Detectar y registrar defectos con severidad y acción correctiva antes de la defensa.

## 2. Alcance
Dentro: registro y autenticación, incidencias (crear, consultar, actualizar, asignar,
estados, filtros, historial, indicadores), reglas de negocio, permisos, rendimiento
del listado y verificación del despliegue.
Fuera: pruebas de penetración, compatibilidad exhaustiva de navegadores y carga
sobre escritura masiva; el enunciado pide carga sobre el listado de incidencias.

## 3. Funcionalidades evaluadas
RF01 registro de usuarios; RF02 autenticación; RF03 registro de incidencias;
RF04 consulta; RF05 actualización; RF06 asignación; RF07 estados; RF08 búsqueda y
filtrado; RF09 historial; RF10 indicadores. Reglas RN1–RN6 según el enunciado.

## 4. Estrategia y niveles
| Nivel | Cantidad mínima | Responsable | Casos |
|---|---:|---|---|
| Unitarias | 8 | Marco | CP-U01 a CP-U08 |
| Integración | 5 | Marco | CP-I01 a CP-I05 |
| Sistema y funcionales | 5 | Katherine | CP-S01 a CP-S06 |
| Negativas y valores límite | 4 | Katherine | CP-N01 a CP-N06 |
| Orientadas a objetos | 3 | Marco | CP-O01 a CP-O03 |
| Rendimiento | Carga y estrés | Katherine | JMeter: 20 usuarios/3 min; estrés 20, 40 y 60 |

Total diseñado: 28 casos (mínimo exigido: 25). Cada caso lleva identificador,
requerimiento relacionado, objetivo, precondiciones, datos de entrada,
procedimiento, resultado esperado, resultado obtenido y estado. Ver
`matriz-casos-prueba.csv` y la matriz de trazabilidad en el Excel del equipo.

Técnicas: partición de equivalencia (prioridades válidas e inválidas), valores
límite (título vacío / un carácter; fecha anterior / misma fecha), transición de
estados (pendiente → en proceso → resuelta → cerrada) y escenarios de usuario
para la validación funcional.

## 5. Herramientas
xUnit y Moq con coverlet para cobertura (Marco); Apache JMeter para carga y
estrés (Katherine); navegador y cliente de API para las pruebas de sistema;
Docker Compose para levantar el ambiente TEST; GitHub Actions para ejecutar la
suite automáticamente. Meta sugerida: 80 % de cobertura de líneas en la lógica
de negocio seleccionada.

## 6. Ambiente y datos de prueba
Ambiente TEST con Docker Compose (base de datos efímera). Datos: un usuario
administrador, un usuario operador, un segundo responsable y al menos seis
incidencias semilla con prioridades, estados y responsables variados. Las
contraseñas de prueba las acuerda el equipo y no se suben al repositorio.

## 7. Criterios de entrada y salida
Entrada: sistema real subido al repositorio, servicios levantados en TEST,
`/health` en 200, usuario de prueba disponible y ruta del listado confirmada.
Salida: 28 casos ejecutados con resultado y evidencia, defectos críticos y
altos cerrados o justificados, reporte de JMeter analizado y cobertura registrada.

## 8. Riesgos
- La rama main no contiene el sistema real, que está en develop (DEF-01): la demostración debe salir de la versión integrada.
- La suite de Marco está en su PR #36 sin fusionar (DEF-02): sus 20 pruebas pasan en el pipeline, pero hasta fusionarla tests/ sigue vacío en develop; falta además su porcentaje de cobertura.
- Certificado HTTPS autofirmado: JMeter y el navegador deben aceptarlo en TEST.
- Usuario de prueba del equipo sin documentar (DEF-03, resuelto localmente: TEST con Docker levantado y usuario creado en la PC de Katherine). La sesión va por cookie, no por Bearer, y sin SMTP no llega la clave temporal (DEF-04).
- Tiempo corto hasta la entrega del 2 de enero de 2027: priorizar casos de
  sistema, negativas y carga; el estrés se recorta antes que la carga.

## 9. Gestión de defectos
Cada defecto lleva identificador, descripción, severidad (crítica, alta, media,
baja), pasos para reproducir, resultado esperado, resultado obtenido, estado
(abierto, en corrección, corregido, verificado, cerrado) y acción correctiva.
Ver `registro-defectos.md`. Un defecto solo se cierra tras reejecutar el caso
que lo detectó.

## 10. Métricas y evidencias
Casos ejecutados/aprobados/fallidos, defectos por severidad y estado, cobertura,
y en JMeter: tiempo medio, p95, máximo, throughput y porcentaje de errores.
Evidencias: capturas del sistema y del pipeline, resultados de la suite,
reporte de cobertura, Aggregate Report de JMeter y logs de `/health`.
Criterio de rendimiento RNF02: con 20 usuarios durante 3 minutos, el 95 % de
las consultas al listado responde en menos de 2 segundos.
