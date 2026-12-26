using IncidentFlow.Domain.Comun;
using IncidentFlow.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace IncidentFlow.Infrastructure.Auditoria;

/// <summary>Qué cambió en un registro. Se serializa en auditoria_pendiente y luego se copia a esta tabla.</summary>
public sealed class CambioAuditado
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid? TrazaId { get; init; }
    public required string Esquema { get; init; }
    public required string Tabla { get; init; }
    public Guid RegistroId { get; init; }
    public required string Accion { get; init; }
    public string? ValoresAntes { get; init; }
    public string? ValoresDespues { get; init; }
    public Guid? UsuarioId { get; init; }
    public string? Correo { get; init; }
    public string? Ip { get; init; }
    public DateTime Fecha { get; init; }
}

public enum CategoriaEvento
{
    Peticion,
    Acceso,
    Consulta,
    Error,
}

public enum NivelEvento
{
    Info,
    Advertencia,
    Error,
}

/// <summary>Petición HTTP, acceso, consulta de auditoría o error de la aplicación.</summary>
public sealed class Evento
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid? TrazaId { get; init; }
    public CategoriaEvento Categoria { get; init; }
    public NivelEvento Nivel { get; init; }
    public required string Mensaje { get; init; }
    public string? Detalle { get; init; }
    public string? Metodo { get; init; }
    public string? Ruta { get; init; }
    public int? CodigoEstado { get; init; }
    public long? DuracionMs { get; init; }
    public string? CuerpoPeticion { get; init; }
    public Guid? UsuarioId { get; init; }
    public string? Correo { get; init; }
    public string? Ip { get; init; }
    public DateTime Fecha { get; init; }
}

/// <summary>Base de auditoría, separada de la operacional. Sus tablas solo admiten inserciones.</summary>
public class AuditoriaDbContext(DbContextOptions<AuditoriaDbContext> opciones) : DbContext(opciones)
{
    public DbSet<CambioAuditado> Cambios => Set<CambioAuditado>();
    public DbSet<Evento> Eventos => Set<Evento>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.HasDefaultSchema(Esquemas.Auditoria);

        modelo.Entity<CambioAuditado>(b =>
        {
            b.ToTable("cambios");
            b.Property(c => c.Id).ValueGeneratedNever();
            b.Property(c => c.Esquema).HasMaxLength(63);
            b.Property(c => c.Tabla).HasMaxLength(63);
            b.Property(c => c.Accion).HasMaxLength(20);
            b.Property(c => c.ValoresAntes).HasColumnType("jsonb");
            b.Property(c => c.ValoresDespues).HasColumnType("jsonb");
            b.Property(c => c.Correo).HasMaxLength(254);
            b.Property(c => c.Ip).HasMaxLength(45);
            b.HasIndex(c => c.Fecha);
            b.HasIndex(c => c.TrazaId);
            b.HasIndex(c => new { c.UsuarioId, c.Fecha });
            b.HasIndex(c => new { c.Tabla, c.RegistroId, c.Fecha });
        });

        modelo.Entity<Evento>(b =>
        {
            b.ToTable("eventos", t =>
            {
                t.HasCheckConstraint("ck_eventos_categoria", ConversoresExtensiones.SoloValores<CategoriaEvento>("categoria"));
                t.HasCheckConstraint("ck_eventos_nivel", ConversoresExtensiones.SoloValores<NivelEvento>("nivel"));
            });
            b.Property(e => e.Id).ValueGeneratedNever();
            b.Property(e => e.Categoria).ComoCodigo();
            b.Property(e => e.Nivel).ComoCodigo();
            b.Property(e => e.Mensaje).HasMaxLength(1000);
            b.Property(e => e.Metodo).HasMaxLength(10);
            b.Property(e => e.Ruta).HasMaxLength(500);
            b.Property(e => e.Correo).HasMaxLength(254);
            b.Property(e => e.Ip).HasMaxLength(45);
            b.HasIndex(e => e.Fecha);
            b.HasIndex(e => e.TrazaId);
            b.HasIndex(e => new { e.UsuarioId, e.Fecha });
            b.HasIndex(e => new { e.Categoria, e.Nivel, e.Fecha });
        });
    }
}
