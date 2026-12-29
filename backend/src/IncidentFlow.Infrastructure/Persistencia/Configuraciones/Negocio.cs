using IncidentFlow.Domain.Configuracion;
using IncidentFlow.Domain.Incidencias;
using IncidentFlow.Domain.Sistema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IncidentFlow.Infrastructure.Persistencia.Configuraciones;

internal sealed class IncidenciaConfiguracion : IEntityTypeConfiguration<Incidencia>
{
    public void Configure(EntityTypeBuilder<Incidencia> b)
    {
        b.ToTable("incidencias", Esquemas.Incidencias, t =>
        {
            t.HasCheckConstraint("ck_incidencias_titulo", "btrim(titulo) <> ''");
            t.HasCheckConstraint("ck_incidencias_prioridad", ConversoresExtensiones.SoloValores<Prioridad>("prioridad"));
            t.HasCheckConstraint("ck_incidencias_estado", ConversoresExtensiones.SoloValores<EstadoIncidencia>("estado"));
            t.HasCheckConstraint("ck_incidencias_fecha_resolucion", "fecha_resolucion >= fecha_registro");
            t.HasCheckConstraint("ck_incidencias_resolucion_estado",
                "(fecha_resolucion IS NOT NULL) = (estado IN ('resuelta', 'cerrada'))");
        });
        b.Property(i => i.FechaCreacion).HasColumnName("fecha_registro");
        b.Property(i => i.Numero).UseIdentityAlwaysColumn();
        b.Property(i => i.Titulo).HasMaxLength(Incidencia.TituloMaximo);
        b.Property(i => i.Descripcion).HasMaxLength(Incidencia.DescripcionMaxima);
        b.Property(i => i.Prioridad).ComoCodigo();
        b.Property(i => i.Estado).ComoCodigo();

        // Evita que una edición simultánea al cierre modifique una incidencia ya cerrada (regla 3).
        b.Property<uint>("Version").IsRowVersion();

        b.HasOne(i => i.Creador).WithMany().HasForeignKey(i => i.CreadorId);
        b.HasOne(i => i.Responsable).WithMany().HasForeignKey(i => i.ResponsableId);

        b.HasIndex(i => i.Numero).IsUnique();
        b.HasIndex(i => i.FechaCreacion);
        b.HasIndex(i => new { i.Estado, i.FechaCreacion });
        b.HasIndex(i => new { i.Prioridad, i.FechaCreacion });
        b.HasIndex(i => new { i.ResponsableId, i.FechaCreacion });
        b.HasIndex(i => new { i.CreadorId, i.FechaCreacion });
    }
}

internal sealed class HistorialCambioConfiguracion : IEntityTypeConfiguration<HistorialCambio>
{
    public void Configure(EntityTypeBuilder<HistorialCambio> b)
    {
        b.ToTable("historial_cambios", Esquemas.Incidencias, t =>
            t.HasCheckConstraint("ck_historial_cambios_accion", ConversoresExtensiones.SoloValores<AccionHistorial>("accion")));
        b.Property(h => h.FechaCreacion).HasColumnName("fecha");
        b.Property(h => h.Accion).ComoCodigo();
        b.Property(h => h.Campo).HasMaxLength(50);
        b.HasOne<Incidencia>().WithMany().HasForeignKey(h => h.IncidenciaId);
        b.HasOne(h => h.Usuario).WithMany().HasForeignKey(h => h.UsuarioId);
        b.HasIndex(h => new { h.IncidenciaId, h.FechaCreacion });
    }
}

internal sealed class ParametroConfiguracion : IEntityTypeConfiguration<Parametro>
{
    public void Configure(EntityTypeBuilder<Parametro> b)
    {
        b.ToTable("parametros", Esquemas.Configuracion, t =>
            t.HasCheckConstraint("ck_parametros_tipo", ConversoresExtensiones.SoloValores<TipoParametro>("tipo")));
        b.Property(p => p.Clave).HasMaxLength(60);
        b.Property(p => p.Valor).HasMaxLength(200);
        b.Property(p => p.Tipo).ComoCodigo();
        b.Property(p => p.Descripcion).HasMaxLength(300);
        b.HasIndex(p => p.Clave).IsUnique().HasFilter(Condiciones.Vigente);
    }
}

internal sealed class CorreoEnviadoConfiguracion : IEntityTypeConfiguration<CorreoEnviado>
{
    public void Configure(EntityTypeBuilder<CorreoEnviado> b)
    {
        b.ToTable("correos_enviados", Esquemas.Sistema, t =>
            t.HasCheckConstraint("ck_correos_enviados_estado", ConversoresExtensiones.SoloValores<EstadoCorreo>("estado")));
        b.Property(c => c.Destinatario).HasMaxLength(254);
        b.Property(c => c.Tipo).HasMaxLength(50);
        b.Property(c => c.Estado).ComoCodigo();
        b.Property(c => c.Error).HasMaxLength(500);
        b.HasIndex(c => c.FechaCreacion);
    }
}

internal sealed class AuditoriaPendienteConfiguracion : IEntityTypeConfiguration<AuditoriaPendiente>
{
    public void Configure(EntityTypeBuilder<AuditoriaPendiente> b)
    {
        b.ToTable("auditoria_pendiente", Esquemas.Sistema);
        b.Property(a => a.Contenido).HasColumnType("jsonb");
        b.Property(a => a.UltimoError).HasMaxLength(500);
        b.HasIndex(a => a.FechaCreacion).HasFilter("procesado_en IS NULL");
    }
}
