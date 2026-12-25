using IncidentFlow.Infrastructure.Auditoria;
using IncidentFlow.Infrastructure.Persistencia;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace IncidentFlow.Api.Http;

/// <summary>La API está sana solo si responden la base operacional y la de auditoría.</summary>
public sealed class SaludBases(IncidentFlowDbContext operacional, AuditoriaDbContext auditoria) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext contexto, CancellationToken ct = default)
    {
        if (!await operacional.Database.CanConnectAsync(ct))
            return HealthCheckResult.Unhealthy("La base operacional no responde.");
        return await auditoria.Database.CanConnectAsync(ct)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("La base de auditoría no responde.");
    }

    public static Task EscribirAsync(HttpContext http, HealthReport reporte) =>
        http.Response.WriteAsJsonAsync(new { status = reporte.Status == HealthStatus.Healthy ? "ok" : "error" });
}
