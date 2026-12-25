using IncidentFlow.Api.Autorizacion;
using IncidentFlow.Application.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IncidentFlow.Api.Controladores;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    ServicioAutenticacion autenticacion, ServicioRecuperacionClave recuperacion, ServicioSesiones sesiones) : ControllerBase
{
    [AllowAnonymous, HttpPost("registro")]
    public Task<MensajeDto> Registrar(SolicitudRegistro solicitud, CancellationToken ct) => autenticacion.RegistrarAsync(solicitud, ct);

    [AllowAnonymous, HttpPost("login")]
    public async Task<PerfilDto> Login(SolicitudLogin solicitud, CancellationToken ct) =>
        Entregar(await autenticacion.IniciarSesionAsync(solicitud, ct));

    [AllowAnonymous, HttpPost("refresco")]
    public async Task<PerfilDto> Refrescar(CancellationToken ct) =>
        Entregar(await autenticacion.RenovarAsync(CookiesSesion.TokenRefresco(Request), ct));

    [AllowAnonymous, HttpPost("cierre")]
    public async Task<IActionResult> Cerrar(CancellationToken ct)
    {
        await autenticacion.CerrarSesionAsync(CookiesSesion.TokenRefresco(Request), ct);
        CookiesSesion.Borrar(Response);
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

    /// <summary>Los tokens van en cookies; la respuesta solo lleva el perfil.</summary>
    private PerfilDto Entregar(TokensEmitidos tokens)
    {
        CookiesSesion.Entregar(Response, tokens);
        return tokens.Usuario;
    }
}
