using IncidentFlow.Application.Auditoria;
using IncidentFlow.Application.Comun;
using IncidentFlow.Application.Configuracion;
using IncidentFlow.Application.Incidencias;
using IncidentFlow.Application.Seguridad;
using IncidentFlow.Application.Usuarios;
using IncidentFlow.Infrastructure.Auditoria;
using IncidentFlow.Infrastructure.Correo;
using IncidentFlow.Infrastructure.Persistencia;
using IncidentFlow.Infrastructure.Persistencia.Repositorios;
using IncidentFlow.Infrastructure.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace IncidentFlow.Infrastructure;

public static class RegistroInfraestructura
{
    private const int LongitudMinimaSecreto = 32;

    public static IServiceCollection AgregarInfraestructura(this IServiceCollection servicios, IConfiguration configuracion)
    {
        servicios.AddHttpContextAccessor();
        servicios.AddMemoryCache();
        servicios.AddSingleton(TimeProvider.System);

        AgregarOpciones(servicios, configuracion);
        AgregarPersistencia(servicios, configuracion);

        servicios.AddScoped<IUsuarioActual, UsuarioActual>();
        servicios.AddSingleton<IHasherClaves, HasherArgon2>();
        servicios.AddSingleton<IGeneradorSecretos, GeneradorSecretos>();
        servicios.AddSingleton<IEmisorTokenAcceso, EmisorTokenAcceso>();
        servicios.AddSingleton<CacheVersionada>();
        servicios.AddScoped<IServicioPermisos, ServicioPermisos>();
        servicios.AddScoped<IParametrosSistema, ParametrosSistemaCache>();
        servicios.AddScoped<IValidadorSesiones, ValidadorSesiones>();
        servicios.AddScoped<ILimitadorAcceso, LimitadorAcceso>();

        servicios.AddSingleton<ColaCorreos>();
        servicios.AddSingleton<INotificadorCorreo, NotificadorCorreo>();
        servicios.AddHostedService<EnviadorCorreos>();

        servicios.AddSingleton<CanalEventos>();
        servicios.AddSingleton<ILoggerProvider, ProveedorLogAuditoria>();
        servicios.AddScoped<IRegistroEventos, RegistroEventos>();
        servicios.AddScoped<IConsultaAuditoria, ConsultaAuditoria>();
        servicios.AddHostedService<EscritorEventos>();
        servicios.AddHostedService<TrasladoAuditoria>();
        return servicios;
    }

    /// <summary>Migra ambas bases y carga los datos iniciales. Se ejecuta antes de aceptar peticiones.</summary>
    public static async Task InicializarBasesAsync(this IServiceProvider servicios, CancellationToken ct = default)
    {
        await using var ambito = servicios.CreateAsyncScope();
        await ambito.ServiceProvider.GetRequiredService<CargaInicial>().EjecutarAsync(ct);
    }

    private static void AgregarOpciones(IServiceCollection servicios, IConfiguration configuracion)
    {
        servicios.AddOptions<OpcionesJwt>().Bind(configuracion.GetSection(OpcionesJwt.Seccion))
            .Validate(o => o.Secret.Length >= LongitudMinimaSecreto, $"Jwt:Secret debe tener al menos {LongitudMinimaSecreto} caracteres.")
            .Validate(o => o.Issuer.Length > 0 && o.Audience.Length > 0, "Faltan Jwt:Issuer o Jwt:Audience.")
            .ValidateOnStart();
        servicios.AddOptions<OpcionesRecuperacion>().Bind(configuracion.GetSection(OpcionesRecuperacion.Seccion))
            .Validate(o => o.Secret.Length >= LongitudMinimaSecreto, $"Recuperacion:Secret debe tener al menos {LongitudMinimaSecreto} caracteres.")
            .ValidateOnStart();
        servicios.AddOptions<OpcionesSmtp>().Bind(configuracion.GetSection(OpcionesSmtp.Seccion))
            .Validate(o => o.Host.Length == 0 || o.Remitente.Length > 0, "Con Smtp:Host definido, falta Smtp:Remitente.")
            .ValidateOnStart();
        servicios.AddOptions<OpcionesSuperAdmin>().Bind(configuracion.GetSection(OpcionesSuperAdmin.Seccion));
    }

    private static void AgregarPersistencia(IServiceCollection servicios, IConfiguration configuracion)
    {
        servicios.AddScoped<InterceptorEntidades>();
        servicios.AddScoped<InterceptorAuditoria>();
        servicios.AddDbContext<IncidentFlowDbContext>((sp, opciones) => opciones
            .UsarPostgres(Conexion(configuracion, "Default"))
            // El orden importa: la auditoría debe ver el borrado ya convertido en borrado lógico.
            .AddInterceptors(sp.GetRequiredService<InterceptorEntidades>(), sp.GetRequiredService<InterceptorAuditoria>())
            // Las consultas que necesitan usuarios eliminados ignoran su filtro de forma explícita.
            .ConfigureWarnings(w => w.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning)));
        servicios.AddDbContext<AuditoriaDbContext>(opciones => opciones.UsarPostgres(Conexion(configuracion, "Auditoria")));

        servicios.AddScoped<IUnidadDeTrabajo, UnidadDeTrabajo>();
        servicios.AddScoped<IRepositorioUsuarios, RepositorioUsuarios>();
        servicios.AddScoped<IRepositorioRoles, RepositorioRoles>();
        servicios.AddScoped<IRepositorioSesiones, RepositorioSesiones>();
        servicios.AddScoped<IRepositorioRecuperaciones, RepositorioRecuperaciones>();
        servicios.AddScoped<IRepositorioParametros, RepositorioParametros>();
        servicios.AddScoped<IRepositorioIncidencias, RepositorioIncidencias>();
        servicios.AddScoped<CargaInicial>();
    }

    private static string Conexion(IConfiguration configuracion, string nombre) =>
        configuracion.GetConnectionString(nombre) is { Length: > 0 } conexion
            ? conexion
            : throw new InvalidOperationException($"Falta la cadena de conexión ConnectionStrings:{nombre}.");
}
