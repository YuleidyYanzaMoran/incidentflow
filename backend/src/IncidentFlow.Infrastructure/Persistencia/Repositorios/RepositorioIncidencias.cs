using IncidentFlow.Application.Comun;
using IncidentFlow.Application.Incidencias;
using IncidentFlow.Domain.Comun;
using IncidentFlow.Domain.Incidencias;
using IncidentFlow.Domain.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace IncidentFlow.Infrastructure.Persistencia.Repositorios;

internal sealed class RepositorioIncidencias(IncidentFlowDbContext db) : IRepositorioIncidencias
{
    /// <summary>
    /// Se ignora solo el filtro de usuarios eliminados: de lo contrario, eliminar a una persona
    /// ocultaría también las incidencias que creó.
    /// </summary>
    private static readonly string[] ConUsuariosEliminados = [FiltrosBorrado.De<Usuario>()];

    public void Agregar(Incidencia incidencia) => db.Add(incidencia);
    public void Agregar(HistorialCambio cambio) => db.Add(cambio);

    public Task<Incidencia?> ObtenerAsync(Guid id, CancellationToken ct = default) =>
        db.Incidencias.IgnoreQueryFilters(ConUsuariosEliminados)
            .Include(i => i.Responsable)
            .FirstOrDefaultAsync(i => i.Id == id, ct);

    public Task<IncidenciaDto?> DetalleAsync(Guid id, CancellationToken ct = default) =>
        Proyectar(Consulta().Where(i => i.Id == id)).FirstOrDefaultAsync(ct);

    public async Task<Pagina<IncidenciaDto>> ListarAsync(FiltroIncidencias filtro, Guid? creadorId, CancellationToken ct = default)
    {
        var consulta = Limitar(Consulta(), creadorId);
        if (filtro.Prioridad is { } prioridad)
            consulta = consulta.Where(i => i.Prioridad == prioridad);
        if (filtro.Estado is { } estado)
            consulta = consulta.Where(i => i.Estado == estado);
        if (filtro.SinAsignar)
            consulta = consulta.Where(i => i.ResponsableId == null);
        else if (filtro.ResponsableId is { } responsableId)
            consulta = consulta.Where(i => i.ResponsableId == responsableId);
        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var patron = Busqueda.Contiene(filtro.Texto);
            consulta = long.TryParse(filtro.Texto.Trim().TrimStart('#'), out var numero)
                ? consulta.Where(i => i.Numero == numero || EF.Functions.ILike(i.Titulo, patron, @"\") || EF.Functions.ILike(i.Descripcion, patron, @"\"))
                : consulta.Where(i => EF.Functions.ILike(i.Titulo, patron, @"\") || EF.Functions.ILike(i.Descripcion, patron, @"\"));
        }

        var total = await consulta.LongCountAsync(ct);
        var ordenada = filtro.Orden switch
        {
            OrdenIncidencias.Antiguas => consulta.OrderBy(i => i.FechaCreacion).ThenBy(i => i.Id),
            OrdenIncidencias.Prioridad => consulta
                .OrderBy(i => i.Prioridad == Prioridad.Critica ? 0
                    : i.Prioridad == Prioridad.Alta ? 1
                    : i.Prioridad == Prioridad.Media ? 2 : 3)
                .ThenByDescending(i => i.FechaCreacion).ThenBy(i => i.Id),
            _ => consulta.OrderByDescending(i => i.FechaCreacion).ThenBy(i => i.Id),
        };
        var elementos = await Proyectar(ordenada.Skip(filtro.Paginacion.Desplazamiento).Take(filtro.Paginacion.Tamano)).ToListAsync(ct);
        return new(elementos, filtro.Paginacion.Numero, filtro.Paginacion.Tamano, total);
    }

    public Task<List<HistorialDto>> HistorialAsync(Guid incidenciaId, CancellationToken ct = default) =>
        db.HistorialCambios.AsNoTracking().IgnoreQueryFilters(ConUsuariosEliminados)
            .Where(h => h.IncidenciaId == incidenciaId)
            .OrderByDescending(h => h.FechaCreacion).ThenByDescending(h => h.Id)
            .Select(h => new HistorialDto(
                h.Accion.ACodigo(), h.Campo, h.ValorAnterior, h.ValorNuevo,
                new PersonaDto(h.UsuarioId, h.Usuario.Nombre), h.FechaCreacion))
            .ToListAsync(ct);

    public async Task<PanelDto> PanelAsync(Guid? creadorId, CancellationToken ct = default)
    {
        var consulta = Limitar(Consulta(), creadorId);
        var estados = await consulta.GroupBy(i => i.Estado)
            .Select(g => new { g.Key, Total = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Total, ct);
        var prioridades = await consulta.GroupBy(i => i.Prioridad)
            .Select(g => new { g.Key, Total = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Total, ct);
        var responsables = await consulta.GroupBy(i => i.ResponsableId)
            .Select(g => new { g.Key, Total = g.Count() }).ToListAsync(ct);

        var ids = responsables.Where(r => r.Key != null).Select(r => r.Key!.Value).ToList();
        var nombres = await db.Usuarios.IgnoreQueryFilters().AsNoTracking()
            .Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Nombre, ct);

        var horas = await consulta.Where(i => i.FechaResolucion != null)
            .Select(i => (double?)(i.FechaResolucion!.Value - i.FechaCreacion).TotalHours)
            .AverageAsync(ct);

        var total = estados.Values.Sum();
        return new PanelDto(
            total,
            estados.GetValueOrDefault(EstadoIncidencia.Pendiente) + estados.GetValueOrDefault(EstadoIncidencia.EnProceso),
            responsables.Where(r => r.Key == null).Sum(r => r.Total),
            [.. Enum.GetValues<EstadoIncidencia>().Select(e => new ConteoDto(e.ACodigo(), estados.GetValueOrDefault(e)))],
            [.. Enum.GetValues<Prioridad>().Select(p => new ConteoDto(p.ACodigo(), prioridades.GetValueOrDefault(p)))],
            [.. responsables.OrderByDescending(r => r.Total).Select(r => new ConteoResponsableDto(
                r.Key is { } id ? new PersonaDto(id, nombres.GetValueOrDefault(id, string.Empty)) : null, r.Total))],
            horas is { } promedio ? Math.Round(promedio, 2) : null);
    }

    private IQueryable<Incidencia> Consulta() =>
        db.Incidencias.AsNoTracking().IgnoreQueryFilters(ConUsuariosEliminados);

    private static IQueryable<Incidencia> Limitar(IQueryable<Incidencia> consulta, Guid? creadorId) =>
        creadorId is { } id ? consulta.Where(i => i.CreadorId == id) : consulta;

    private static IQueryable<IncidenciaDto> Proyectar(IQueryable<Incidencia> consulta) =>
        consulta.Select(i => new IncidenciaDto(
            i.Id, i.Numero, i.Titulo, i.Descripcion, i.Prioridad.ACodigo(), i.Estado.ACodigo(),
            new PersonaDto(i.CreadorId, i.Creador.Nombre),
            i.Responsable == null ? null : new PersonaDto(i.Responsable.Id, i.Responsable.Nombre),
            i.FechaCreacion, i.FechaActualizacion, i.FechaResolucion));
}
