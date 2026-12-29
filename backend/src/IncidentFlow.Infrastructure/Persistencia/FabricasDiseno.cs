using IncidentFlow.Infrastructure.Auditoria;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace IncidentFlow.Infrastructure.Persistencia;

/// <summary>Configuración común de los contextos, en ejecución y al generar migraciones.</summary>
internal static class ConfiguracionContexto
{
    public static DbContextOptionsBuilder UsarPostgres(this DbContextOptionsBuilder opciones, string conexion) =>
        opciones
            // Por defecto esta tabla iría a "public"; HasDefaultSchema no la mueve.
            .UseNpgsql(conexion, pg => pg.MigrationsHistoryTable(Esquemas.TablaMigraciones, Esquemas.Sistema))
            .UseSnakeCaseNamingConvention();
}

/// <summary>Solo para "dotnet ef migrations": no se conecta a ninguna base.</summary>
internal sealed class FabricaIncidentFlow : IDesignTimeDbContextFactory<IncidentFlowDbContext>
{
    public IncidentFlowDbContext CreateDbContext(string[] args)
    {
        var opciones = new DbContextOptionsBuilder<IncidentFlowDbContext>();
        opciones.UsarPostgres("Host=localhost;Database=incidentflow_diseno");
        return new(opciones.Options);
    }
}

/// <inheritdoc cref="FabricaIncidentFlow"/>
internal sealed class FabricaAuditoria : IDesignTimeDbContextFactory<AuditoriaDbContext>
{
    public AuditoriaDbContext CreateDbContext(string[] args)
    {
        var opciones = new DbContextOptionsBuilder<AuditoriaDbContext>();
        opciones.UsarPostgres("Host=localhost;Database=incidentflow_auditoria_diseno");
        return new(opciones.Options);
    }
}
