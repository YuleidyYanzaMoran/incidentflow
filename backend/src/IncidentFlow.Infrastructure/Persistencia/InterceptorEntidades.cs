using IncidentFlow.Application.Comun;
using IncidentFlow.Domain.Comun;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace IncidentFlow.Infrastructure.Persistencia;

/// <summary>
/// Convierte todo borrado en borrado lógico y mantiene la fecha de actualización. Una entidad que no
/// admite borrado lógico (historial, sesiones, auditoría) no se puede eliminar.
/// </summary>
public sealed class InterceptorEntidades(IUsuarioActual actual, TimeProvider reloj) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData datos, InterceptionResult<int> resultado)
    {
        Aplicar(datos.Context);
        return base.SavingChanges(datos, resultado);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData datos, InterceptionResult<int> resultado, CancellationToken ct = default)
    {
        Aplicar(datos.Context);
        return base.SavingChangesAsync(datos, resultado, ct);
    }

    private void Aplicar(DbContext? contexto)
    {
        if (contexto is null)
            return;

        var ahora = reloj.GetUtcNow().UtcDateTime;
        foreach (var entrada in contexto.ChangeTracker.Entries<Entidad>().ToList())
        {
            if (entrada.State == EntityState.Deleted)
            {
                if (entrada.Entity is not EntidadEliminable eliminada)
                    throw new InvalidOperationException($"{entrada.Metadata.ClrType.Name} no admite borrado.");
                entrada.State = EntityState.Unchanged;
                eliminada.MarcarEliminado(ahora, actual.UsuarioId);
                entrada.DetectChanges();
            }

            if (entrada.State == EntityState.Modified && entrada.Entity is EntidadEliminable modificada)
                modificada.FechaActualizacion = ahora;
        }
    }
}
