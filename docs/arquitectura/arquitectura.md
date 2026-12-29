# Arquitectura de IncidentFlow

## Diagrama

```mermaid
flowchart LR
    U[Usuario / Navegador] -->|HTTPS :443| N[Nginx<br/>proxy inverso]
    N -->|"/"| F[Frontend<br/>Next.js :3000]
    N -->|"/api"| B[Backend<br/>.NET API REST :8080]
    F -.->|llamadas /api vía Nginx| N
    B -->|SQL operacional| D1[(Base operacional<br/>DB_NAME)]
    B -->|SQL auditoría: solo inserción| D2[(Base de auditoría<br/>AUDIT_DB_NAME)]
    B -.->|SMTP| M[Servidor de correo]
    B --> L[Logs de aplicación]
    B -.->|GET /health: ambas bases| H[Verificación del despliegue<br/>run.sh · monitor.sh · pipeline]
    subgraph Red interna de contenedores
      N
      F
      B
      subgraph PG["PostgreSQL :5432 · una instancia con volumen persistente"]
        D1
        D2
      end
    end
```

## Componentes
| Componente | Tecnología | Responsabilidad | Puerto |
|---|---|---|---|
| Proxy | Nginx | Termina HTTPS, enruta tráfico, único servicio expuesto | 443 interno; publicado: DEV 8443, TEST 9443, PROD 443 |
| Frontend | Next.js, React y styled-components | Interfaz: acceso, incidencias, panel, usuarios, configuración y auditoría | 3000 (interno) |
| Backend | ASP.NET Core Web API (.NET 11) | API REST, reglas de negocio, autenticación JWT con hash Argon2id, historial, `/health` | 8080 (interno) |
| Base de datos | PostgreSQL 17 | Una instancia con dos bases: la operacional (usuarios, incidencias e historial) y la de auditoría (cambios y eventos, solo inserción). Conexión por variables de entorno | 5432 (interno) |
| Orquestación | Docker / Docker Compose | Levanta y conecta los servicios | — |
| CI/CD | GitHub Actions | Analiza, prueba, construye, valida Compose, despliega en demo y verifica | — |

## Justificación
- **Monolito modular en el backend:** el alcance (10 RF y 6 reglas) no justifica microservicios. Un solo backend con módulos separados (Incidencias, Usuarios, Autenticación) mantiene la mantenibilidad (RNF05) sin complejidad innecesaria.
- **Frontend y backend separados:** dan los dos servicios de aplicación diferenciados que pide el enunciado y permiten que Franklin trabaje cada uno de forma independiente.
- **Nginx como único punto de entrada:** concentra el HTTPS, evita exponer el backend y la base de datos, y simplifica la seguridad básica.
- **Contenedores:** garantizan portabilidad y reproducibilidad (RNF04): el mismo `compose.yaml` funciona en DEV, TEST y la demostración.
- **Base de datos en volumen:** los datos sobreviven al reinicio de contenedores, lo que permite demostrar la recuperación ante fallos.

## Backend

Clean Architecture en cuatro proyectos dentro de `backend/src/`. Las dependencias apuntan siempre hacia el dominio.

| Proyecto | Contenido | Depende de |
|---|---|---|
| `IncidentFlow.Domain` | Entidades, reglas de negocio y excepciones | — |
| `IncidentFlow.Application` | Casos de uso, DTO e interfaces | Domain |
| `IncidentFlow.Infrastructure` | EF Core, seguridad, correo, auditoría y carga inicial | Application |
| `IncidentFlow.Api` | Controladores, autorización, manejo de errores y arranque | Application, Infrastructure |

### Reglas de negocio

| # | Regla | Dónde se aplica |
|---|---|---|
| 1 | No se registra una incidencia sin título | `Incidencia` y un `CHECK` en la base |
| 2 | La prioridad es baja, media, alta o crítica | `Prioridad` y un `CHECK` |
| 3 | Una incidencia cerrada no se modifica sin reabrirla | `Incidencia` |
| 4 | Solo se asigna a un usuario registrado (técnico o administrador activo) | `GestorIncidencias` y clave foránea |
| 5 | La fecha de resolución no es anterior a la de registro | `Incidencia` y un `CHECK` |
| 6 | Sin permisos administrativos no se eliminan incidencias | Permiso del módulo e `Incidencia` |

Flujo de estados: `pendiente → en_proceso → resuelta → cerrada`. Reabrir devuelve la incidencia a `en_proceso` y borra su fecha de resolución.

### Bases de datos y esquemas

Hay dos bases en el mismo servidor PostgreSQL. **Ningún objeto se crea en `public`.**

| Base | Esquema | Tablas |
|---|---|---|
| Operacional (`DB_NAME`) | `seguridad` | usuarios, roles, módulos, permisos, sesiones, tokens de refresco, recuperaciones e intentos de acceso |
| | `configuracion` | parámetros del sistema |
| | `incidencias` | incidencias e historial de cambios |
| | `sistema` | cola de auditoría, correos enviados y migraciones |
| Auditoría (`AUDIT_DB_NAME`) | `auditoria` | `cambios` y `eventos`; unos triggers rechazan `UPDATE`, `DELETE` y `TRUNCATE` |
| | `sistema` | migraciones |

- **Borrado lógico:** nada se elimina físicamente. La fila se marca con `eliminado_en` y `eliminado_por`, y un filtro global la oculta.
- **Carga inicial:** al arrancar se aplican las migraciones y se insertan los módulos, roles, plantilla de permisos, parámetros y el superadministrador que falten. Nunca sobrescribe lo que se cambió desde el panel.

### Seguridad

- **Permisos:** cada rol tiene una plantilla de lectura, escritura, actualización y eliminación por módulo. A un usuario concreto solo se le pueden *quitar* permisos de esa plantilla. Se consultan en el servidor, no se leen del token.
- **Roles iniciales:** superadministrador, administrador, técnico y usuario. El administrador gestiona técnicos y usuarios; el usuario solo ve sus propias incidencias.
- **Sesiones:** un JWT de acceso de 15 minutos y un token de refresco rotatorio. Ambos viajan solo en cookies `HttpOnly`, `Secure` y `SameSite=Strict`; la API no acepta la cabecera `Authorization`. Cerrar una sesión invalida su token de acceso.
- **CSRF:** como el navegador envía las cookies por su cuenta, `ProteccionOrigen` rechaza las peticiones que modifican datos si vienen de otro origen.
- **Contraseñas:** Argon2id (`NSec.Cryptography`). La contraseña inicial es aleatoria, también la del superadministrador; llega solo por correo y hay que cambiarla al entrar.
- **Bloqueo progresivo:** por correo y por IP, con límites y tiempos editables en `/api/configuracion/parametros`.

### Auditoría

- `cambios` guarda los valores anteriores y nuevos de cada registro. Se escribe primero en la base operacional, en la misma transacción que el cambio, y un proceso lo traslada después: si la base de auditoría cae, no se pierde.
- `eventos` guarda peticiones, accesos y errores. Se escribe en segundo plano y es de mejor esfuerzo: puede perder datos si esa base cae.
- Todo lo ocurrido en una petición comparte `traza_id`, que también se devuelve en la cabecera `X-Traza-Id`.
- Las contraseñas, tokens y códigos se reemplazan por `***`.

## Frontend

Next.js con App Router en `frontend/src/`. Las pantallas se dibujan en el navegador: Next solo entrega la página y todos los datos vienen de `/api`.

| Carpeta | Contenido |
|---|---|
| `app/` | Rutas. `(publico)` es el acceso y `(privado)` exige sesión |
| `modulos/` | Tipos, consultas y componentes de cada área: incidencias, usuarios, configuración, auditoría y acceso |
| `componentes/` | Piezas compartidas (`ui/`) y estructura de la página (`disposicion/`) |
| `lib/` | Cliente de la API, sesión, avisos y formatos |
| `estilos/` | Tema claro y oscuro, con variables CSS |

- **Sesión:** JavaScript nunca ve los tokens, que van en cookies `HttpOnly`, así que un script inyectado no puede copiarlos. Al abrir la página o vencer el JWT se renueva la sesión con la cookie de refresco. Las pestañas renuevan por turnos, porque el token de refresco es de un solo uso.
- **Permisos:** la interfaz oculta lo que el usuario no puede hacer, pero quien autoriza siempre es el backend.
- **Menú:** se arma con los módulos del perfil. El nombre, el icono, el orden, la visibilidad y el estado se cambian en Configuración; un módulo con submódulos visibles se muestra como submenú. Las rutas están en el código (`navegacion.ts`), porque cada una necesita una pantalla programada.
- **Filtros de incidencias:** viven en la URL, para conservarlos al volver del detalle y poder compartirlos.

## Ambientes
| Aspecto | DEV | TEST | PROD / Demo |
|---|---|---|---|
| Propósito | Desarrollo y depuración | Pruebas automatizadas (CI) | Versión final para la defensa |
| Archivos | `compose.yaml` + `compose.dev.yaml`, `.env.dev` | `compose.yaml` + `compose.test.yaml`, `.env.test` | `compose.yaml` + `compose.prod.yaml`, `.env.prod` |
| Nivel de logs | Debug | Information | Information / Warning |
| Base de datos | Local, con volumen | Efímera, se recrea en cada ejecución | Volumen persistente |
| Certificado HTTPS | Autofirmado | Autofirmado | Autofirmado (o válido si hay dominio) |
| Secretos | `.env.dev` local, fuera de Git | Secretos de GitHub Actions | `.env.prod` en el servidor, fuera de Git |
| Puerto HTTPS publicado | 8443 | 9443 | 443 |
| Puerto HTTP (redirige a HTTPS) | 8080 | 9080 | 80 |
| `ASPNETCORE_ENVIRONMENT` | Development | Testing | Production |
| Reinicio automático | No | No | Sí (`unless-stopped`) |
| Acceso directo para depurar | PostgreSQL y backend, solo en `127.0.0.1` | No | No |

Los archivos `.env.*` reales y las claves privadas de los certificados **nunca** se suben al repositorio; solo `.env.example`.

## Verificación y monitoreo
- `GET /health` responde 200 si el backend, la base operacional y la de auditoría están operativos.
- El pipeline y `run.sh` consultan `/health` tras el despliegue.
- `scripts/monitor.sh` registra métricas básicas (tiempos de `/health`, CPU y memoria por contenedor, peticiones por código HTTP, errores recientes) y automatiza la prueba de fallo controlado: detiene `backend`, `db` o `frontend`, mide la detección, muestra los logs, restaura el servicio y verifica la recuperación. Ver `docs/monitoreo/README.md`.
- El pipeline repite esa prueba en cada ejecución (trabajo `deploy-demo`).

## Riesgos y decisiones pendientes
1. **Motor de contenedores:** se usa Docker y Docker Compose, como exige el enunciado. Los scripts detectan Podman como alternativa, pero no es el motor oficial del proyecto.
2. **Puertos ocupados:** otro programa del equipo puede usar el puerto publicado (ocurrió con PostgreSQL local). Los puertos se configuran en cada `.env.*` (`HTTPS_PORT`, `HTTP_PORT`, `DB_HOST_PORT`, `BACKEND_HOST_PORT`); dentro de la red de contenedores, Nginx siempre escucha en el 443.
3. **Certificados autofirmados:** JMeter, `curl` y el pipeline deben ignorar la validación del certificado (`curl -k`) en DEV y TEST.
4. **Argon2id en .NET:** resuelto con `NSec.Cryptography`.
5. **.NET 11 es STS:** tiene soporte hasta noviembre de 2028, suficiente para este proyecto. Las imágenes `sdk:11.0` y `aspnet:11.0` se construyen correctamente.
6. **Claves de Data Protection sin persistir:** el backend registra una advertencia porque `/home/app/.aspnet/DataProtection-Keys` está dentro del contenedor y se pierde al destruirlo. Hallazgo del monitoreo; el responsable del backend debe confirmar si algún dato protegido depende de esas claves.
