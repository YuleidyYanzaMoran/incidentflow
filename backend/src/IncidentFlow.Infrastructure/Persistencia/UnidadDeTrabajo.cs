using IncidentFlow.Application.Comun;
using IncidentFlow.Domain.Excepciones;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace IncidentFlow.Infrastructure.Persistencia;

internal sealed class UnidadDeTrabajo(IncidentFlowDbContext db) : IUnidadDeTrabajo
{
    public async Task GuardarAsync(CancellationToken ct = default)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ReglaNegocioException("Otra persona modificó este registro. Vuelva a cargarlo e intente de nuevo.", "CONFLICTO_EDICION");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ReglaNegocioException("Ya existe un registro con esos datos.", "REGISTRO_DUPLICADO");
        }
    }

    public async Task EnTransaccionAsync(Func<Task> operacion, CancellationToken ct = default)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        await operacion();
        await transaccion.CommitAsync(ct);
    }
}
