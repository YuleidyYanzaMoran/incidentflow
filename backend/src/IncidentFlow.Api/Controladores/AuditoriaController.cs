using IncidentFlow.Api.Autorizacion;
using IncidentFlow.Application.Auditoria;
using IncidentFlow.Application.Comun;
using IncidentFlow.Domain.Seguridad;
using Microsoft.AspNetCore.Mvc;

namespace IncidentFlow.Api.Controladores;

[ApiController]
[Route("api/auditoria")]
public sealed class AuditoriaController(ServicioAuditoria auditoria) : ControllerBase
{
    [HttpGet("cambios"), RequierePermiso(CodigosModulo.Auditoria, Accion.Lectura)]
    public Task<Pagina<CambioDto>> Cambios(
        [FromQuery(Name = "usuario_id")] Guid? usuarioId, [FromQuery] string? tabla, [FromQuery(Name = "registro_id")] Guid? registroId,
        [FromQuery] string? accion, [FromQuery] DateTimeOffset? desde, [FromQuery] DateTimeOffset? hasta,
        [FromQuery] int? pagina, [FromQuery] int? tamano, CancellationToken ct) =>
        auditoria.CambiosAsync(new FiltroCambios(usuarioId, tabla, registroId, accion, desde, hasta, new Paginacion(pagina, tamano)), ct);

    [HttpGet("eventos"), RequierePermiso(CodigosModulo.Auditoria, Accion.Lectura)]
    public Task<Pagina<EventoDto>> Eventos(
        [FromQuery(Name = "usuario_id")] Guid? usuarioId, [FromQuery] string? categoria, [FromQuery] string? nivel, [FromQuery] string? texto,
        [FromQuery] DateTimeOffset? desde, [FromQuery] DateTimeOffset? hasta,
        [FromQuery] int? pagina, [FromQuery] int? tamano, CancellationToken ct) =>
        auditoria.EventosAsync(new FiltroEventos(usuarioId, categoria, nivel, texto, desde, hasta, new Paginacion(pagina, tamano)), ct);

    [HttpGet("trazas/{trazaId:guid}"), RequierePermiso(CodigosModulo.Auditoria, Accion.Lectura)]
    public Task<TrazaDto> Traza(Guid trazaId, CancellationToken ct) => auditoria.TrazaAsync(trazaId, ct);
}
