using System.Text.Json;
using IncidentFlow.Application.Comun;
using IncidentFlow.Application.Seguridad;

namespace IncidentFlow.Application.Auditoria;

public sealed record FiltroCambios(
    Guid? UsuarioId, string? Tabla, Guid? RegistroId, string? Accion, DateTimeOffset? Desde, DateTimeOffset? Hasta, Paginacion Paginacion);

public sealed record FiltroEventos(
    Guid? UsuarioId, string? Categoria, string? Nivel, string? Texto, DateTimeOffset? Desde, DateTimeOffset? Hasta, Paginacion Paginacion);

public sealed record CambioDto(
    Guid Id, Guid? TrazaId, string Esquema, string Tabla, Guid RegistroId, string Accion,
    JsonElement? ValoresAntes, JsonElement? ValoresDespues, Guid? UsuarioId, string? Correo, string? Ip, DateTime Fecha);

public sealed record EventoDto(
    Guid Id, Guid? TrazaId, string Categoria, string Nivel, string Mensaje, string? Detalle, string? Metodo, string? Ruta,
    int? CodigoEstado, long? DuracionMs, string? CuerpoPeticion, Guid? UsuarioId, string? Correo, string? Ip, DateTime Fecha);

/// <summary>Todo lo que ocurrió en una misma petición.</summary>
public sealed record TrazaDto(Guid TrazaId, IReadOnlyList<EventoDto> Eventos, IReadOnlyList<CambioDto> Cambios);

public interface IConsultaAuditoria
{
    Task<Pagina<CambioDto>> CambiosAsync(FiltroCambios filtro, CancellationToken ct = default);
    Task<Pagina<EventoDto>> EventosAsync(FiltroEventos filtro, CancellationToken ct = default);
    Task<TrazaDto> TrazaAsync(Guid trazaId, CancellationToken ct = default);
}

/// <summary>Consulta de la auditoría. Cada consulta también queda registrada.</summary>
public sealed class ServicioAuditoria(IConsultaAuditoria consulta, IRegistroEventos eventos)
{
    public Task<Pagina<CambioDto>> CambiosAsync(FiltroCambios filtro, CancellationToken ct)
    {
        eventos.Consulta("Consulta de cambios en la auditoría");
        return consulta.CambiosAsync(filtro, ct);
    }

    public Task<Pagina<EventoDto>> EventosAsync(FiltroEventos filtro, CancellationToken ct)
    {
        eventos.Consulta("Consulta de eventos en la auditoría");
        return consulta.EventosAsync(filtro, ct);
    }

    public Task<TrazaDto> TrazaAsync(Guid trazaId, CancellationToken ct)
    {
        eventos.Consulta($"Consulta de la traza {trazaId}");
        return consulta.TrazaAsync(trazaId, ct);
    }
}
