using IncidentFlow.Api.Autorizacion;
using IncidentFlow.Application.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IncidentFlow.Api.Controladores;

/// <summary>Lo que recibe el cliente al entrar. El token de refresco va aparte, en una cookie que JavaScript no puede leer.</summary>
public sealed record SesionIniciadaDto(string TokenAcceso, DateTime Expira, PerfilDto Usuario);

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    ServicioAutenticacion autenticacion, ServicioRecuperacionClave recuperacion, ServicioSesiones sesiones) : ControllerBase
{
    private const string CookieRefresco = "incidentflow_refresco";

    [AllowAnonymous, HttpPost("registro")]
    public Task<MensajeDto> Registrar(SolicitudRegistro solicitud, CancellationToken ct) => autenticacion.RegistrarAsync(solicitud, ct);

    [AllowAnonymous, HttpPost("login")]
    public async Task<SesionIniciadaDto> Login(SolicitudLogin solicitud, CancellationToken ct) =>
        Entregar(await autenticacion.IniciarSesionAsync(solicitud, ct));

    [AllowAnonymous, HttpPost("refresco")]
    public async Task<SesionIniciadaDto> Refrescar(CancellationToken ct) =>
        Entregar(await autenticacion.RenovarAsync(Request.Cookies[CookieRefresco], ct));

    [AllowAnonymous, HttpPost("cierre")]
    public async Task<IActionResult> Cerrar(CancellationToken ct)
    {
        await autenticacion.CerrarSesionAsync(Request.Cookies[CookieRefresco], ct);
        Response.Cookies.Delete(CookieRefresco, OpcionesCookie(null));
        return NoContent();
    }

    [AllowAnonymous, HttpPost("recuperar")]
    public Task<RecuperacionSolicitadaDto> Recuperar(SolicitudRecuperacion solicitud, CancellationToken ct) =>
        recuperacion.SolicitarAsync(solicitud, ct);

    [AllowAnonymous, HttpPost("recuperar/confirmar")]
    public async Task<IActionResult> ConfirmarRecuperacion(ConfirmacionRecuperacion confirmacion, CancellationToken ct)
    {
        await recuperacion.ConfirmarAsync(confirmacion, ct);
        return NoContent();
    }

    [PermiteClaveTemporal, HttpPost("cambiar-clave")]
    public async Task<IActionResult> CambiarClave(SolicitudCambioClave solicitud, CancellationToken ct)
    {
        await autenticacion.CambiarClaveAsync(solicitud, ct);
        return NoContent();
    }

    [PermiteClaveTemporal, HttpGet("yo")]
    public Task<PerfilDto> Yo(CancellationToken ct) => autenticacion.PerfilAsync(ct);

    [HttpGet("sesiones")]
    public Task<IReadOnlyList<SesionDto>> Sesiones(CancellationToken ct) => sesiones.ListarPropiasAsync(ct);

    [HttpDelete("sesiones/{id:guid}")]
    public async Task<IActionResult> CerrarSesion(Guid id, CancellationToken ct)
    {
        await sesiones.CerrarPropiaAsync(id, ct);
        return NoContent();
    }

    private SesionIniciadaDto Entregar(TokensEmitidos tokens)
    {
        Response.Cookies.Append(CookieRefresco, tokens.TokenRefresco, OpcionesCookie(tokens.TokenRefrescoExpira));
        Response.Headers.CacheControl = "no-store";
        return new(tokens.TokenAcceso, tokens.TokenAccesoExpira, tokens.Usuario);
    }

    private static CookieOptions OpcionesCookie(DateTime? expira) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/api/auth",
        Expires = expira,
        IsEssential = true,
    };
}
