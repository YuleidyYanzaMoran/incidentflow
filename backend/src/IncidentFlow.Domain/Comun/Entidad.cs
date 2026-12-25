namespace IncidentFlow.Domain.Comun;

/// <summary>Base de toda entidad persistida. Las fechas siempre están en UTC.</summary>
public abstract class Entidad
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public DateTime FechaCreacion { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Entidad que admite borrado lógico. Nada se elimina físicamente: la fila se marca con
/// <see cref="EliminadoEn"/> y deja de aparecer en las consultas normales.
/// </summary>
public abstract class EntidadEliminable : Entidad
{
    public DateTime? FechaActualizacion { get; set; }
    public DateTime? EliminadoEn { get; private set; }
    public Guid? EliminadoPor { get; private set; }

    public bool EstaEliminado => EliminadoEn is not null;

    public void MarcarEliminado(DateTime ahora, Guid? usuarioId)
    {
        if (EstaEliminado)
            return;
        EliminadoEn = ahora;
        EliminadoPor = usuarioId;
    }
}
