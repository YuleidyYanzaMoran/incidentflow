# Arquitectura de IncidentFlow

## Diagrama

```mermaid
flowchart LR
    U[Usuario / Navegador] -->|HTTPS :443| N[Nginx<br/>proxy inverso]
    N -->|"/"| F[Frontend<br/>Next.js :3000]
    N -->|"/api"| B[Backend<br/>.NET API REST :8080]
    F -.->|llamadas /api vía Nginx| N
    B -->|SQL| D[(PostgreSQL :5432<br/>volumen persistente)]
    B --> L[Logs de aplicación]
    B -.->|GET /health| H[Verificación de despliegue]
    subgraph Red interna de contenedores
      N
      F
      B
      D
    end
```

## Componentes
| Componente | Tecnología | Responsabilidad | Puerto |
|---|---|---|---|
| Proxy | Nginx | Termina HTTPS, enruta tráfico, único servicio expuesto | 443 (externo) |
| Frontend | Next.js | Interfaz: login, incidencias, filtros, panel | 3000 (interno) |
| Backend | ASP.NET Core Web API (.NET 11) | API REST, reglas de negocio, autenticación JWT con hash Argon2id, historial, `/health` | 8080 (interno) |
| Base de datos | PostgreSQL | Persistencia de usuarios, incidencias e historial; conexión por variables de entorno | 5432 (interno) |
| Orquestación | Podman / Compose | Levanta y conecta los servicios | — |
| CI/CD | GitHub Actions | Analiza, prueba, construye, valida Compose, despliega en demo y verifica | — |

## Justificación
- **Monolito modular en el backend:** el alcance (10 RF y 6 reglas) no justifica microservicios. Un solo backend con módulos separados (Incidencias, Usuarios, Autenticación) mantiene la mantenibilidad (RNF05) sin complejidad innecesaria.
- **Frontend y backend separados:** dan los dos servicios de aplicación diferenciados que pide el enunciado y permiten que Franklin trabaje cada uno de forma independiente.
- **Nginx como único punto de entrada:** concentra el HTTPS, evita exponer el backend y la base de datos, y simplifica la seguridad básica.
- **Contenedores:** garantizan portabilidad y reproducibilidad (RNF04): el mismo `compose.yaml` funciona en DEV, TEST y la demostración.
- **Base de datos en volumen:** los datos sobreviven al reinicio de contenedores, lo que permite demostrar la recuperación ante fallos.

## Ambientes
| Aspecto | DEV | TEST | PROD / Demo |
|---|---|---|---|
| Propósito | Desarrollo y depuración | Pruebas automatizadas (CI) | Versión final para la defensa |
| Archivos | `compose.yaml` + `compose.dev.yaml`, `.env.dev` | `compose.yaml` + `compose.test.yaml`, `.env.test` | `compose.yaml` + `compose.prod.yaml`, `.env.prod` |
| Nivel de logs | Debug | Information | Information / Warning |
| Base de datos | Local, con volumen | Efímera, se recrea en cada ejecución | Volumen persistente |
| Certificado HTTPS | Autofirmado | Autofirmado | Autofirmado (o válido si hay dominio) |
| Secretos | `.env.dev` local, fuera de Git | Secretos de GitHub Actions | `.env.prod` en el servidor, fuera de Git |

Los archivos `.env.*` reales y las claves privadas de los certificados **nunca** se suben al repositorio; solo `.env.example`.

## Verificación y monitoreo
- `GET /health` responde 200 si el backend y la base de datos están operativos.
- El pipeline y `run.sh` consultan `/health` tras el despliegue.
- Prueba de fallo controlado: detener el contenedor `backend` o `db`, observar el fallo en `/health` y en los logs, reiniciarlo y comprobar la recuperación.

## Riesgos y decisiones pendientes
1. **Podman frente a Docker:** el enunciado exige Docker y Docker Compose. Se usan archivos estándar y los scripts detectan el motor disponible; confirmar con el docente que Podman es aceptable.
2. **Puerto 443 sin privilegios:** Podman sin root no puede publicar puertos menores a 1024 por defecto. Alternativa: publicar `8443:443` en DEV y mantener 443 dentro de Nginx.
3. **Certificados autofirmados:** JMeter, `curl` y el pipeline deben ignorar la validación del certificado (`curl -k`) en DEV y TEST.
4. **Argon2id en .NET:** no viene en ASP.NET Identity (usa PBKDF2); requiere un paquete NuGet. Franklin debe confirmar cuál usará.
5. **.NET 11 es STS:** tiene soporte hasta noviembre de 2028, suficiente para este proyecto. Hay que verificar al construir el Dockerfile que las imágenes `sdk` y `aspnet` de la serie 11.0 estén disponibles en el registro.
