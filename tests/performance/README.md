# Pruebas de rendimiento

El plan `carga.jmx` mide el listado `GET /api/incidencias` y usa `GET /health` como referencia. La sesión se recibe por la propiedad `ACCESS_COOKIE` para no guardar credenciales en el repositorio.

## Ejecuciones

```bash
jmeter -n -t tests/performance/carga.jmx -Jusers=20 -Jduration=180 -JACCESS_COOKIE="access_token=..." -l reports/jmeter/carga.jtl -e -o reports/jmeter/carga-html
jmeter -n -t tests/performance/carga.jmx -Jusers=20 -Jduration=60 -JACCESS_COOKIE="access_token=..." -l reports/jmeter/estres-20.jtl
jmeter -n -t tests/performance/carga.jmx -Jusers=40 -Jduration=60 -JACCESS_COOKIE="access_token=..." -l reports/jmeter/estres-40.jtl
jmeter -n -t tests/performance/carga.jmx -Jusers=60 -Jduration=60 -JACCESS_COOKIE="access_token=..." -l reports/jmeter/estres-60.jtl
```

El certificado HTTPS del entorno local es autofirmado; JMeter lo acepta mediante `https.default.protocol=TLSv1.3` y la configuración del entorno de pruebas. Los resultados bajo `reports/` son temporales y no se versionan.
