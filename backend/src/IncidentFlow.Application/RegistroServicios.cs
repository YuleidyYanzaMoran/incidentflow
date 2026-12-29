using IncidentFlow.Application.Auditoria;
using IncidentFlow.Application.Configuracion;
using IncidentFlow.Application.Incidencias;
using IncidentFlow.Application.Seguridad;
using IncidentFlow.Application.Usuarios;
using Microsoft.Extensions.DependencyInjection;

namespace IncidentFlow.Application;

public static class RegistroServicios
{
    public static IServiceCollection AgregarAplicacion(this IServiceCollection servicios) => servicios
        .AddScoped<ServicioSesiones>()
        .AddScoped<ServicioAutenticacion>()
        .AddScoped<ServicioRecuperacionClave>()
        .AddScoped<ServicioUsuarios>()
        .AddScoped<ServicioRoles>()
        .AddScoped<ServicioParametros>()
        .AddScoped<GestorIncidencias>()
        .AddScoped<ServicioAuditoria>();
}
