using IncidentFlow.Application.Comun;
using IncidentFlow.Application.Seguridad;
using IncidentFlow.Application.Usuarios;
using IncidentFlow.Domain.Comun;
using IncidentFlow.Domain.Excepciones;
using IncidentFlow.Domain.Incidencias;
using IncidentFlow.Domain.Seguridad;

namespace IncidentFlow.Application.Incidencias;

public sealed record PersonaDto(Guid Id, string Nombre);

public sealed record IncidenciaDto(
    Guid Id, long Numero, string Titulo, string Descripcion, string Prioridad, string Estado,
    PersonaDto Creador, PersonaDto? Responsable,
    DateTime FechaRegistro, DateTime? FechaActualizacion, DateTime? FechaResolucion);

public sealed record HistorialDto(
    string Accion, string? Campo, string? ValorAnterior, string? ValorNuevo, PersonaDto Usuario, DateTime Fecha);

public sealed record DatosIncidencia(string? Titulo, string? Descripcion, string? Prioridad);
public sealed record AsignacionIncidencia(Guid? ResponsableId);
public sealed record CambioEstadoIncidencia(string? Estado, DateTimeOffset? FechaResolucion);

public enum OrdenIncidencias
{
    Recientes,
    Antiguas,
    Prioridad,
}

public sealed record FiltroIncidencias(
    string? Texto, Prioridad? Prioridad, EstadoIncidencia? Estado, Guid? ResponsableId, bool SinAsignar,
    OrdenIncidencias Orden, Paginacion Paginacion);

public sealed record ConteoDto(string Clave, int Total);
public sealed record ConteoResponsableDto(PersonaDto? Responsable, int Total);

public sealed record PanelDto(
    int Total, int Abiertas, int SinAsignar,
    IReadOnlyList<ConteoDto> PorEstado, IReadOnlyList<ConteoDto> PorPrioridad, IReadOnlyList<ConteoResponsableDto> PorResponsable,
    double? HorasPromedioResolucion);

public interface IRepositorioIncidencias
{
    void Agregar(Incidencia incidencia);
    void Agregar(HistorialCambio cambio);

    /// <summary>Incidencia para modificar, con su responsable actual.</summary>
    Task<Incidencia?> ObtenerAsync(Guid id, CancellationToken ct = default);
    Task<IncidenciaDto?> DetalleAsync(Guid id, CancellationToken ct = default);

    /// <summary>Si <paramref name="creadorId"/> no es null, limita el resultado a sus incidencias.</summary>
    Task<Pagina<IncidenciaDto>> ListarAsync(FiltroIncidencias filtro, Guid? creadorId, CancellationToken ct = default);
    Task<List<HistorialDto>> HistorialAsync(Guid incidenciaId, CancellationToken ct = default);
    Task<PanelDto> PanelAsync(Guid? creadorId, CancellationToken ct = default);
}

/// <summary>Casos de uso de incidencias (RF03 a RF10). Las reglas de negocio viven en <see cref="Incidencia"/>.</summary>
public sealed class GestorIncidencias(
    IRepositorioIncidencias incidencias,
    IRepositorioUsuarios usuarios,
    IServicioPermisos permisos,
    IUnidadDeTrabajo unidad,
    IUsuarioActual actual,
    TimeProvider reloj)
{
    public async Task<Pagina<IncidenciaDto>> ListarAsync(FiltroIncidencias filtro, CancellationToken ct) =>
        await incidencias.ListarAsync(filtro, await LimiteCreadorAsync(ct), ct);

    public async Task<IncidenciaDto> DetalleAsync(Guid id, CancellationToken ct)
    {
        var detalle = await incidencias.DetalleAsync(id, ct);
        var creador = await LimiteCreadorAsync(ct);
        return detalle is not null && (creador is null || detalle.Creador.Id == creador) ? detalle : throw NoExiste();
    }

    public async Task<IReadOnlyList<HistorialDto>> HistorialAsync(Guid id, CancellationToken ct)
    {
        await DetalleAsync(id, ct);
        return await incidencias.HistorialAsync(id, ct);
    }

    public async Task<PanelDto> PanelAsync(CancellationToken ct) =>
        await incidencias.PanelAsync(await LimiteCreadorAsync(ct), ct);

    public async Task<IReadOnlyList<PersonaDto>> ResponsablesAsync(CancellationToken ct) =>
        [.. (await usuarios.ResponsablesAsync(ct)).Select(u => new PersonaDto(u.Id, u.Nombre))];

    public async Task<IncidenciaDto> RegistrarAsync(DatosIncidencia datos, CancellationToken ct)
    {
        var ahora = Ahora;
        var autor = actual.ExigirId();
        var incidencia = new Incidencia(datos.Titulo, datos.Descripcion, LeerPrioridad(datos.Prioridad), autor, ahora);
        incidencias.Agregar(incidencia);
        incidencias.Agregar(new HistorialCambio(incidencia.Id, autor, AccionHistorial.Creacion, null, ahora));
        return await GuardarAsync(incidencia.Id, ct);
    }

    public async Task<IncidenciaDto> ActualizarAsync(Guid id, DatosIncidencia datos, CancellationToken ct)
    {
        var incidencia = await AccesibleAsync(id, ct);
        var cambios = incidencia.ActualizarDatos(datos.Titulo, datos.Descripcion, LeerPrioridad(datos.Prioridad));
        return await GuardarCambiosAsync(incidencia, AccionHistorial.Actualizacion, cambios, ct);
    }

    public async Task<IncidenciaDto> AsignarAsync(Guid id, AsignacionIncidencia asignacion, CancellationToken ct)
    {
        var incidencia = await AccesibleAsync(id, ct);
        Usuario? responsable = null;
        if (asignacion.ResponsableId is { } responsableId)
        {
            // Regla 4: la clave foránea aceptaría un usuario eliminado; el repositorio no lo devuelve.
            responsable = await usuarios.ObtenerAsync(responsableId, ct)
                ?? throw new ReglaNegocioException("El responsable debe ser un usuario registrado y activo.", "RESPONSABLE_INVALIDO");
        }
        var cambios = incidencia.Asignar(responsable);
        return await GuardarCambiosAsync(incidencia, AccionHistorial.Asignacion, cambios, ct);
    }

    public async Task<IncidenciaDto> CambiarEstadoAsync(Guid id, CambioEstadoIncidencia cambio, CancellationToken ct)
    {
        if (!CodigoEnum.TryParse<EstadoIncidencia>(cambio.Estado, out var estado))
            throw new ValidacionException("El estado debe ser pendiente, en_proceso, resuelta o cerrada.", "ESTADO_INVALIDO");
        var incidencia = await AccesibleAsync(id, ct);
        var cambios = incidencia.CambiarEstado(estado, cambio.FechaResolucion?.UtcDateTime, Ahora);
        return await GuardarCambiosAsync(incidencia, AccionHistorial.CambioEstado, cambios, ct);
    }

    /// <summary>Regla 6: además del permiso, exige un rol administrativo. El borrado es lógico.</summary>
    public async Task EliminarAsync(Guid id, CancellationToken ct)
    {
        var incidencia = await AccesibleAsync(id, ct);
        var autor = actual.ExigirId();
        var ahora = Ahora;
        incidencia.Eliminar((await PermisosAsync(ct)).Rol.EsAdministrativo, autor, ahora);
        incidencias.Agregar(new HistorialCambio(id, autor, AccionHistorial.Eliminacion, null, ahora));
        await unidad.GuardarAsync(ct);
    }

    private DateTime Ahora => reloj.GetUtcNow().UtcDateTime;

    private static NoEncontradoException NoExiste() => new("La incidencia no existe.");

    private static Prioridad LeerPrioridad(string? prioridad) =>
        CodigoEnum.TryParse<Prioridad>(prioridad, out var valor)
            ? valor
            : throw new ValidacionException("La prioridad debe ser baja, media, alta o critica.", "PRIORIDAD_INVALIDA");

    private async Task<PermisosUsuario> PermisosAsync(CancellationToken ct) =>
        await permisos.ObtenerAsync(actual.ExigirId(), ct) ?? throw new NoAutenticadoException("Debe iniciar sesión.");

    /// <summary>Id del usuario si su rol solo alcanza a sus propias incidencias; null si alcanza todas.</summary>
    private async Task<Guid?> LimiteCreadorAsync(CancellationToken ct)
    {
        var vigentes = await PermisosAsync(ct);
        return vigentes.Rol.AlcanceIncidencias == AlcanceIncidencias.Todas ? null : vigentes.UsuarioId;
    }

    private async Task<Incidencia> AccesibleAsync(Guid id, CancellationToken ct)
    {
        var incidencia = await incidencias.ObtenerAsync(id, ct);
        var creador = await LimiteCreadorAsync(ct);
        return incidencia is not null && (creador is null || incidencia.CreadorId == creador) ? incidencia : throw NoExiste();
    }

    private async Task<IncidenciaDto> GuardarCambiosAsync(
        Incidencia incidencia, AccionHistorial accion, IReadOnlyList<CambioCampo> cambios, CancellationToken ct)
    {
        var autor = actual.ExigirId();
        var ahora = Ahora;
        foreach (var cambio in cambios)
            incidencias.Agregar(new HistorialCambio(incidencia.Id, autor, accion, cambio, ahora));
        return await GuardarAsync(incidencia.Id, ct);
    }

    private async Task<IncidenciaDto> GuardarAsync(Guid id, CancellationToken ct)
    {
        await unidad.GuardarAsync(ct);
        return await incidencias.DetalleAsync(id, ct) ?? throw NoExiste();
    }
}
