using IncidentFlow.Application.Comun;
using IncidentFlow.Application.Seguridad;
using IncidentFlow.Domain.Excepciones;
using IncidentFlow.Domain.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;

namespace IncidentFlow.Api.Autorizacion;

/// <summary>Exige un permiso vigente sobre un módulo. Se consulta en cada petición, no se lee del token.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class RequierePermisoAttribute(string modulo, Accion accion) : Attribute, IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext contexto)
    {
        var permisos = await contexto.HttpContext.PermisosAsync();
        if (!permisos.Tiene(modulo, accion))
            throw new AccesoDenegadoException("No tiene permiso para realizar esta acción.");
    }
}

/// <summary>Acción disponible aunque el usuario aún deba cambiar su contraseña temporal.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class PermiteClaveTemporalAttribute : Attribute;

/// <summary>Filtro global: con una contraseña temporal solo se puede cambiarla, ver el perfil o salir.</summary>
public sealed class FiltroClaveTemporal : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext contexto)
    {
        var metadatos = contexto.ActionDescriptor.EndpointMetadata;
        if (metadatos.OfType<IAllowAnonymous>().Any() || metadatos.OfType<PermiteClaveTemporalAttribute>().Any())
            return;
        if ((await contexto.HttpContext.PermisosAsync()).DebeCambiarClave)
            throw new AccesoDenegadoException("Debe cambiar su contraseña temporal para continuar.", "DEBE_CAMBIAR_CLAVE");
    }
}

internal static class PermisosHttp
{
    public static async Task<PermisosUsuario> PermisosAsync(this HttpContext http)
    {
        var servicios = http.RequestServices;
        var usuarioId = servicios.GetRequiredService<IUsuarioActual>().ExigirId();
        return await servicios.GetRequiredService<IServicioPermisos>().ObtenerAsync(usuarioId, http.RequestAborted)
            ?? throw new NoAutenticadoException("Debe iniciar sesión.");
    }
}
