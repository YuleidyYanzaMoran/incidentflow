using System.Reflection;
using IncidentFlow.Domain.Comun;
using IncidentFlow.Domain.Configuracion;
using IncidentFlow.Domain.Incidencias;
using IncidentFlow.Domain.Seguridad;
using IncidentFlow.Domain.Sistema;
using Microsoft.EntityFrameworkCore;

namespace IncidentFlow.Infrastructure.Persistencia;

public static class Esquemas
{
    public const string Seguridad = "seguridad";
    public const string Configuracion = "configuracion";
    public const string Incidencias = "incidencias";
    public const string Sistema = "sistema";
    public const string Auditoria = "auditoria";
    public const string TablaMigraciones = "__EFMigrationsHistory";
}

/// <summary>Nombres de los filtros de borrado lógico, para poder ignorarlos de uno en uno.</summary>
public static class FiltrosBorrado
{
    public static string De<T>() where T : EntidadEliminable => $"borrado_{typeof(T).Name}";
}

/// <summary>Base operacional. Cada tabla vive en un esquema propio; "public" no se usa.</summary>
public class IncidentFlowDbContext(DbContextOptions<IncidentFlowDbContext> opciones) : DbContext(opciones)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<Modulo> Modulos => Set<Modulo>();
    public DbSet<RolModulo> RolModulos => Set<RolModulo>();
    public DbSet<UsuarioModulo> UsuarioModulos => Set<UsuarioModulo>();
    public DbSet<Sesion> Sesiones => Set<Sesion>();
    public DbSet<TokenRefresco> TokensRefresco => Set<TokenRefresco>();
    public DbSet<RecuperacionClave> RecuperacionesClave => Set<RecuperacionClave>();
    public DbSet<IntentoAcceso> IntentosAcceso => Set<IntentoAcceso>();
    public DbSet<Parametro> Parametros => Set<Parametro>();
    public DbSet<Incidencia> Incidencias => Set<Incidencia>();
    public DbSet<HistorialCambio> HistorialCambios => Set<HistorialCambio>();
    public DbSet<CorreoEnviado> CorreosEnviados => Set<CorreoEnviado>();
    public DbSet<AuditoriaPendiente> AuditoriaPendiente => Set<AuditoriaPendiente>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.ApplyConfigurationsFromAssembly(typeof(IncidentFlowDbContext).Assembly);

        var filtrar = typeof(IncidentFlowDbContext).GetMethod(nameof(FiltrarEliminados), BindingFlags.NonPublic | BindingFlags.Static)!;
        foreach (var entidad in modelo.Model.GetEntityTypes().ToList())
        {
            modelo.Entity(entidad.ClrType).Property(nameof(Entidad.Id)).ValueGeneratedNever();
            if (entidad.ClrType.IsAssignableTo(typeof(EntidadEliminable)))
                filtrar.MakeGenericMethod(entidad.ClrType).Invoke(null, [modelo]);
            foreach (var clave in entidad.GetForeignKeys())
                clave.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }

    private static void FiltrarEliminados<T>(ModelBuilder modelo) where T : EntidadEliminable =>
        modelo.Entity<T>().HasQueryFilter(FiltrosBorrado.De<T>(), e => e.EliminadoEn == null);
}
