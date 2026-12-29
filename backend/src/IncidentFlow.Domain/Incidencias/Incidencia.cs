using IncidentFlow.Domain.Comun;
using IncidentFlow.Domain.Excepciones;
using IncidentFlow.Domain.Seguridad;

namespace IncidentFlow.Domain.Incidencias;

public enum Prioridad
{
    Baja,
    Media,
    Alta,
    Critica,
}

public enum EstadoIncidencia
{
    Pendiente,
    EnProceso,
    Resuelta,
    Cerrada,
}

/// <summary>Un campo modificado, para el historial (RF09).</summary>
public sealed record CambioCampo(string Campo, string? Anterior, string? Nuevo);

/// <summary>
/// Incidencia tecnológica. Concentra las reglas de negocio 1 (título obligatorio), 2 (prioridad
/// válida), 3 (cerrada no se modifica), 4 (responsable registrado), 5 (fecha de resolución) y
/// 6 (solo un administrador elimina).
/// </summary>
public class Incidencia : EntidadEliminable
{
    public const int TituloMaximo = 200;
    public const int DescripcionMaxima = 5000;

    /// <summary>Margen para diferencias de reloj entre el cliente y el servidor.</summary>
    private static readonly TimeSpan ToleranciaReloj = TimeSpan.FromMinutes(1);

    private Incidencia() { }

    public Incidencia(string? titulo, string? descripcion, Prioridad prioridad, Guid creadorId, DateTime ahora)
    {
        Titulo = ValidarTitulo(titulo);
        Descripcion = ValidarDescripcion(descripcion);
        Prioridad = ValidarPrioridad(prioridad);
        CreadorId = creadorId;
        FechaCreacion = ahora;
    }

    /// <summary>Número secuencial visible para las personas; lo asigna la base de datos.</summary>
    public long Numero { get; private set; }

    public string Titulo { get; private set; } = null!;
    public string Descripcion { get; private set; } = null!;
    public Prioridad Prioridad { get; private set; }
    public EstadoIncidencia Estado { get; private set; } = EstadoIncidencia.Pendiente;
    public Guid CreadorId { get; private set; }
    public Usuario Creador { get; private set; } = null!;
    public Guid? ResponsableId { get; private set; }
    public Usuario? Responsable { get; private set; }
    public DateTime? FechaResolucion { get; private set; }

    public IReadOnlyList<CambioCampo> ActualizarDatos(string? titulo, string? descripcion, Prioridad prioridad)
    {
        ExigirAbierta();
        var nuevoTitulo = ValidarTitulo(titulo);
        var nuevaDescripcion = ValidarDescripcion(descripcion);
        ValidarPrioridad(prioridad);

        var cambios = new List<CambioCampo>();
        if (nuevoTitulo != Titulo)
            cambios.Add(new("titulo", Titulo, nuevoTitulo));
        if (nuevaDescripcion != Descripcion)
            cambios.Add(new("descripcion", Descripcion, nuevaDescripcion));
        if (prioridad != Prioridad)
            cambios.Add(new("prioridad", Prioridad.ACodigo(), prioridad.ACodigo()));

        Titulo = nuevoTitulo;
        Descripcion = nuevaDescripcion;
        Prioridad = prioridad;
        return cambios;
    }

    /// <summary>Asigna un responsable, o lo quita si es null.</summary>
    public IReadOnlyList<CambioCampo> Asignar(Usuario? responsable)
    {
        ExigirAbierta();
        if (responsable is not null)
        {
            if (responsable.EstaEliminado || !responsable.Activo)
                throw new ReglaNegocioException("El responsable debe ser un usuario registrado y activo.", "RESPONSABLE_INVALIDO");
            if (!responsable.Rol.PuedeSerResponsable)
                throw new ReglaNegocioException("El responsable debe ser un técnico o un administrador.", "RESPONSABLE_INVALIDO");
        }
        if (responsable?.Id == ResponsableId)
            return [];

        var cambio = new CambioCampo("responsable", Responsable?.Nombre, responsable?.Nombre);
        Responsable = responsable;
        ResponsableId = responsable?.Id;
        return [cambio];
    }

    /// <summary>
    /// Flujo: pendiente → en_proceso → resuelta → cerrada. Volver a en_proceso desde resuelta o
    /// cerrada es reabrir, y borra la fecha de resolución.
    /// </summary>
    public IReadOnlyList<CambioCampo> CambiarEstado(EstadoIncidencia nuevo, DateTime? fechaResolucion, DateTime ahora)
    {
        var permitido = (Estado, nuevo) is
            (EstadoIncidencia.Pendiente, EstadoIncidencia.EnProceso) or
            (EstadoIncidencia.EnProceso, EstadoIncidencia.Resuelta) or
            (EstadoIncidencia.Resuelta, EstadoIncidencia.Cerrada) or
            (EstadoIncidencia.Resuelta, EstadoIncidencia.EnProceso) or
            (EstadoIncidencia.Cerrada, EstadoIncidencia.EnProceso);
        if (!permitido)
        {
            throw new ReglaNegocioException(
                $"No se puede pasar una incidencia de '{Estado.ACodigo()}' a '{nuevo.ACodigo()}'.", "TRANSICION_INVALIDA");
        }
        if (fechaResolucion is not null && nuevo != EstadoIncidencia.Resuelta)
            throw new ValidacionException("La fecha de resolución solo se indica al resolver la incidencia.");

        var cambios = new List<CambioCampo> { new("estado", Estado.ACodigo(), nuevo.ACodigo()) };
        var fechaAnterior = FechaResolucion;

        if (nuevo == EstadoIncidencia.Resuelta)
            FechaResolucion = ValidarFechaResolucion(fechaResolucion ?? ahora, ahora);
        else if (nuevo == EstadoIncidencia.EnProceso)
            FechaResolucion = null;

        if (FechaResolucion != fechaAnterior)
            cambios.Add(new("fecha_resolucion", fechaAnterior?.ToString("O"), FechaResolucion?.ToString("O")));

        Estado = nuevo;
        return cambios;
    }

    public void Eliminar(bool esAdministrativo, Guid usuarioId, DateTime ahora)
    {
        if (!esAdministrativo)
            throw new AccesoDenegadoException("Solo un usuario con permisos administrativos puede eliminar incidencias.");
        MarcarEliminado(ahora, usuarioId);
    }

    private void ExigirAbierta()
    {
        if (Estado == EstadoIncidencia.Cerrada)
            throw new ReglaNegocioException("La incidencia está cerrada: debe reabrirla antes de modificarla.", "INCIDENCIA_CERRADA");
    }

    private static string ValidarTitulo(string? titulo)
    {
        if (string.IsNullOrWhiteSpace(titulo))
            throw new ValidacionException("El título de la incidencia es obligatorio.", "TITULO_OBLIGATORIO");
        var valor = titulo.Trim();
        return valor.Length <= TituloMaximo
            ? valor
            : throw new ValidacionException($"El título admite hasta {TituloMaximo} caracteres.");
    }

    private static string ValidarDescripcion(string? descripcion)
    {
        var valor = descripcion?.Trim() ?? string.Empty;
        return valor.Length <= DescripcionMaxima
            ? valor
            : throw new ValidacionException($"La descripción admite hasta {DescripcionMaxima} caracteres.");
    }

    private static Prioridad ValidarPrioridad(Prioridad prioridad) =>
        Enum.IsDefined(prioridad)
            ? prioridad
            : throw new ValidacionException("La prioridad debe ser baja, media, alta o critica.", "PRIORIDAD_INVALIDA");

    private DateTime ValidarFechaResolucion(DateTime fecha, DateTime ahora)
    {
        if (fecha < FechaCreacion)
            throw new ValidacionException("La fecha de resolución no puede ser anterior a la fecha de registro.", "FECHA_RESOLUCION_INVALIDA");
        if (fecha > ahora + ToleranciaReloj)
            throw new ValidacionException("La fecha de resolución no puede estar en el futuro.", "FECHA_RESOLUCION_INVALIDA");
        return fecha;
    }
}

public enum AccionHistorial
{
    Creacion,
    Actualizacion,
    Asignacion,
    CambioEstado,
    Eliminacion,
}

/// <summary>Historial visible de una incidencia (RF09). Es inmutable.</summary>
public class HistorialCambio : Entidad
{
    private HistorialCambio() { }

    public HistorialCambio(Guid incidenciaId, Guid usuarioId, AccionHistorial accion, CambioCampo? cambio, DateTime ahora)
    {
        IncidenciaId = incidenciaId;
        UsuarioId = usuarioId;
        Accion = accion;
        Campo = cambio?.Campo;
        ValorAnterior = cambio?.Anterior;
        ValorNuevo = cambio?.Nuevo;
        FechaCreacion = ahora;
    }

    public Guid IncidenciaId { get; private set; }
    public Guid UsuarioId { get; private set; }
    public Usuario Usuario { get; private set; } = null!;
    public AccionHistorial Accion { get; private set; }
    public string? Campo { get; private set; }
    public string? ValorAnterior { get; private set; }
    public string? ValorNuevo { get; private set; }
}
