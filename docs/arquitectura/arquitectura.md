# Arquitectura de IncidentFlow

## Diagrama

```mermaid
flowchart LR
    U[Usuario / Navegador] -->|HTTPS :443| N[Nginx<br/>proxy inverso]
    N -->|"/"| F[Frontend<br/>Next.js :3000]
    N -->|"/api"| B[Backend<br/>.NET API REST :8080]
    F -.->|llamadas /api vía Nginx| N
    B -->|SQL| D[(PostgreSQL :5432<br/>bases operacional y auditoría)]
    B -.->|SMTP| M[Servidor de correo]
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
| Frontend | Next.js, React y styled-components | Interfaz: acceso, incidencias, panel, usuarios, configuración y auditoría | 3000 (interno) |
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

Los archivos `.env.*` reales y las claves privadas de los certificados **nunca** se suben al repositorio; solo `.env.example`.

## Verificación y monitoreo
- `GET /health` responde 200 si el backend, la base operacional y la de auditoría están operativos.
- El pipeline y `run.sh` consultan `/health` tras el despliegue.
- Prueba de fallo controlado: detener el contenedor `backend` o `db`, observar el fallo en `/health` y en los logs, reiniciarlo y comprobar la recuperación.

## Riesgos y decisiones pendientes
1. **Podman frente a Docker:** el enunciado exige Docker y Docker Compose. Se usan archivos estándar y los scripts detectan el motor disponible; confirmar con el docente que Podman es aceptable.
2. **Puerto 443 sin privilegios:** Podman sin root no puede publicar puertos menores a 1024 por defecto. Alternativa: publicar `8443:443` en DEV y mantener 443 dentro de Nginx.
3. **Certificados autofirmados:** JMeter, `curl` y el pipeline deben ignorar la validación del certificado (`curl -k`) en DEV y TEST.
4. **Argon2id en .NET:** resuelto con `NSec.Cryptography`.
5. **.NET 11 es STS:** tiene soporte hasta noviembre de 2028, suficiente para este proyecto. Hay que verificar al construir el Dockerfile que las imágenes `sdk` y `aspnet` de la serie 11.0 estén disponibles en el registro.
