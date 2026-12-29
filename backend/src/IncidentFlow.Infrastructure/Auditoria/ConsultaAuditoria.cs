using System.Text.Json;
using IncidentFlow.Application.Auditoria;
using IncidentFlow.Application.Comun;
using IncidentFlow.Domain.Comun;
using IncidentFlow.Domain.Excepciones;
using IncidentFlow.Infrastructure.Persistencia.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace IncidentFlow.Infrastructure.Auditoria;

internal sealed class ConsultaAuditoria(AuditoriaDbContext db) : IConsultaAuditoria
{
    private const int MaximoPorTraza = 500;

    public async Task<Pagina<CambioDto>> CambiosAsync(FiltroCambios filtro, CancellationToken ct = default)
    {
        var consulta = db.Cambios.AsNoTracking();
        if (filtro.UsuarioId is { } usuarioId)
            consulta = consulta.Where(c => c.UsuarioId == usuarioId);
        if (!string.IsNullOrWhiteSpace(filtro.Tabla))
            consulta = consulta.Where(c => c.Tabla == filtro.Tabla);
        if (filtro.RegistroId is { } registroId)
            consulta = consulta.Where(c => c.RegistroId == registroId);
        if (filtro.Accion?.ToUpperInvariant() is { Length: > 0 } accion)
            consulta = consulta.Where(c => c.Accion == accion);
        if (filtro.Desde?.UtcDateTime is { } desde)
            consulta = consulta.Where(c => c.Fecha >= desde);
        if (filtro.Hasta?.UtcDateTime is { } hasta)
            consulta = consulta.Where(c => c.Fecha <= hasta);

        var total = await consulta.LongCountAsync(ct);
        var filas = await consulta.OrderByDescending(c => c.Fecha).ThenByDescending(c => c.Id)
            .Skip(filtro.Paginacion.Desplazamiento).Take(filtro.Paginacion.Tamano).ToListAsync(ct);
        return new([.. filas.Select(ADto)], filtro.Paginacion.Numero, filtro.Paginacion.Tamano, total);
    }

    public async Task<Pagina<EventoDto>> EventosAsync(FiltroEventos filtro, CancellationToken ct = default)
    {
        var consulta = db.Eventos.AsNoTracking();
        if (filtro.UsuarioId is { } usuarioId)
            consulta = consulta.Where(e => e.UsuarioId == usuarioId);
        if (!string.IsNullOrWhiteSpace(filtro.Categoria))
        {
            var categoria = Leer<CategoriaEvento>(filtro.Categoria, "La categoría no es válida.");
            consulta = consulta.Where(e => e.Categoria == categoria);
        }
        if (!string.IsNullOrWhiteSpace(filtro.Nivel))
        {
            var nivel = Leer<NivelEvento>(filtro.Nivel, "El nivel no es válido.");
            consulta = consulta.Where(e => e.Nivel == nivel);
        }
        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var patron = Busqueda.Contiene(filtro.Texto);
            consulta = consulta.Where(e => EF.Functions.ILike(e.Mensaje, patron, @"\")
                || (e.Correo != null && EF.Functions.ILike(e.Correo, patron, @"\"))
                || (e.Ruta != null && EF.Functions.ILike(e.Ruta, patron, @"\")));
        }
        if (filtro.Desde?.UtcDateTime is { } desde)
            consulta = consulta.Where(e => e.Fecha >= desde);
        if (filtro.Hasta?.UtcDateTime is { } hasta)
            consulta = consulta.Where(e => e.Fecha <= hasta);

        var total = await consulta.LongCountAsync(ct);
        var filas = await consulta.OrderByDescending(e => e.Fecha).ThenByDescending(e => e.Id)
            .Skip(filtro.Paginacion.Desplazamiento).Take(filtro.Paginacion.Tamano).ToListAsync(ct);
        return new([.. filas.Select(ADto)], filtro.Paginacion.Numero, filtro.Paginacion.Tamano, total);
    }

    public async Task<TrazaDto> TrazaAsync(Guid trazaId, CancellationToken ct = default)
    {
        var eventos = await db.Eventos.AsNoTracking().Where(e => e.TrazaId == trazaId)
            .OrderBy(e => e.Fecha).Take(MaximoPorTraza).ToListAsync(ct);
        var cambios = await db.Cambios.AsNoTracking().Where(c => c.TrazaId == trazaId)
            .OrderBy(c => c.Fecha).Take(MaximoPorTraza).ToListAsync(ct);
        return new(trazaId, [.. eventos.Select(ADto)], [.. cambios.Select(ADto)]);
    }

    private static T Leer<T>(string valor, string mensaje) where T : struct, Enum =>
        CodigoEnum.TryParse<T>(valor, out var leido) ? leido : throw new ValidacionException(mensaje);

    private static CambioDto ADto(CambioAuditado c) => new(
        c.Id, c.TrazaId, c.Esquema, c.Tabla, c.RegistroId, c.Accion, Json(c.ValoresAntes), Json(c.ValoresDespues),
        c.UsuarioId, c.Correo, c.Ip, c.Fecha);

    private static EventoDto ADto(Evento e) => new(
        e.Id, e.TrazaId, e.Categoria.ACodigo(), e.Nivel.ACodigo(), e.Mensaje, e.Detalle, e.Metodo, e.Ruta,
        e.CodigoEstado, e.DuracionMs, e.CuerpoPeticion, e.UsuarioId, e.Correo, e.Ip, e.Fecha);

    private static JsonElement? Json(string? texto) =>
        texto is null ? null : JsonSerializer.Deserialize<JsonElement>(texto);
}
