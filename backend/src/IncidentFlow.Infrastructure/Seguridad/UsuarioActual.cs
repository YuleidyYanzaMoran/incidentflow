using IncidentFlow.Application.Comun;
using Microsoft.AspNetCore.Http;

namespace IncidentFlow.Infrastructure.Seguridad;

public static class Reclamos
{
    public const string Usuario = "sub";
    public const string Sesion = "sid";
    public const string Correo = "email";
}

/// <summary>Lee los datos de quien hace la petición desde el token y la conexión.</summary>
public sealed class UsuarioActual(IHttpContextAccessor contexto) : IUsuarioActual
{
    /// <summary>Clave de HttpContext.Items con el identificador de la petición.</summary>
    public const string ItemTraza = "traza_id";

    private HttpContext? Http => contexto.HttpContext;

    public Guid? UsuarioId => LeerGuid(Reclamos.Usuario);
    public Guid? SesionId => LeerGuid(Reclamos.Sesion);
    public string? Correo => Http?.User.FindFirst(Reclamos.Correo)?.Value;
    public string? AgenteUsuario => Http?.Request.Headers.UserAgent.ToString() is { Length: > 0 } agente ? agente : null;
    public Guid? TrazaId => Http?.Items[ItemTraza] as Guid?;

    public string? Ip
    {
        get
        {
            var ip = Http?.Connection.RemoteIpAddress;
            return (ip is { IsIPv4MappedToIPv6: true } ? ip.MapToIPv4() : ip)?.ToString();
        }
    }

    private Guid? LeerGuid(string reclamo) =>
        Guid.TryParse(Http?.User.FindFirst(reclamo)?.Value, out var valor) ? valor : null;
}
