using System.Text.Json;
using IncidentFlow.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace IncidentFlow.Infrastructure.Auditoria;

/// <summary>
/// Copia los cambios pendientes a la base de auditoría. Si esa base no responde, los cambios
/// esperan en la operacional y se reintenta; el id evita duplicarlos.
/// </summary>
internal sealed class TrasladoAuditoria(IServiceScopeFactory ambitos, TimeProvider reloj, ILogger<TrasladoAuditoria> log) : BackgroundService
{
    private const int TamanoLote = 100;
    private static readonly TimeSpan Espera = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan EsperaTrasError = TimeSpan.FromSeconds(15);

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var espera = Espera;
            try
            {
                if (await TrasladarLoteAsync(ct) == TamanoLote)
                    continue;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                log.LogError(ex, "No se pudieron trasladar los cambios a la base de auditoría. Se reintentará.");
                espera = EsperaTrasError;
            }

            try
            {
                await Task.Delay(espera, reloj, ct);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task<int> TrasladarLoteAsync(CancellationToken ct)
    {
        await using var ambito = ambitos.CreateAsyncScope();
        var operacional = ambito.ServiceProvider.GetRequiredService<IncidentFlowDbContext>();
        var lote = await operacional.AuditoriaPendiente.AsNoTracking()
            .Where(a => a.ProcesadoEn == null)
            .OrderBy(a => a.FechaCreacion).ThenBy(a => a.Id)
            .Take(TamanoLote)
            .ToListAsync(ct);
        if (lote.Count == 0)
            return 0;

        var pendientesIds = lote.Select(a => a.Id).ToList();
        try
        {
            var auditoria = ambito.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
            var cambios = lote.Select(a => JsonSerializer.Deserialize<CambioAuditado>(a.Contenido)!).ToList();
            var ids = cambios.Select(c => c.Id).ToList();
            var yaCopiados = await auditoria.Cambios.Where(c => ids.Contains(c.Id)).Select(c => c.Id).ToListAsync(ct);
            auditoria.Cambios.AddRange(cambios.ExceptBy(yaCopiados, c => c.Id));
            await auditoria.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var error = ex.GetBaseException().Message;
            error = error.Length > 500 ? error[..500] : error;
            await operacional.AuditoriaPendiente.Where(a => pendientesIds.Contains(a.Id))
                .ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.Intentos, a => a.Intentos + 1)
                    .SetProperty(a => a.UltimoError, error), ct);
            throw;
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        await operacional.AuditoriaPendiente.Where(a => pendientesIds.Contains(a.Id))
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.ProcesadoEn, ahora), ct);
        return lote.Count;
    }
}
