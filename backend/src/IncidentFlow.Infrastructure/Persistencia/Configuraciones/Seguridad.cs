using IncidentFlow.Domain.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IncidentFlow.Infrastructure.Persistencia.Configuraciones;

internal static class Condiciones
{
    /// <summary>Los índices únicos solo consideran filas vigentes.</summary>
    public const string Vigente = "eliminado_en IS NULL";
}

internal sealed class UsuarioConfiguracion : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> b)
    {
        b.ToTable("usuarios", Esquemas.Seguridad, t => t.HasCheckConstraint("ck_usuarios_correo", "correo = lower(correo)"));
        b.Property(u => u.Nombre).HasMaxLength(150);
        b.Property(u => u.Correo).HasMaxLength(254);
        b.Property(u => u.HashContrasena).HasMaxLength(200);
        b.HasIndex(u => u.Correo).IsUnique().HasFilter(Condiciones.Vigente);
        b.HasOne(u => u.Rol).WithMany().HasForeignKey(u => u.RolId);
        b.HasMany(u => u.Restricciones).WithOne().HasForeignKey(r => r.UsuarioId);
    }
}

internal sealed class RolConfiguracion : IEntityTypeConfiguration<Rol>
{
    public void Configure(EntityTypeBuilder<Rol> b)
    {
        b.ToTable("roles", Esquemas.Seguridad, t =>
        {
            t.HasCheckConstraint("ck_roles_nivel", "nivel BETWEEN 1 AND 99");
            t.HasCheckConstraint("ck_roles_alcance", ConversoresExtensiones.SoloValores<AlcanceIncidencias>("alcance_incidencias"));
        });
        b.Property(r => r.Codigo).HasMaxLength(60);
        b.Property(r => r.Nombre).HasMaxLength(50);
        b.Property(r => r.AlcanceIncidencias).ComoCodigo();
        b.HasIndex(r => r.Codigo).IsUnique().HasFilter(Condiciones.Vigente);
        b.HasMany(r => r.Permisos).WithOne().HasForeignKey(p => p.RolId);
    }
}

internal sealed class ModuloConfiguracion : IEntityTypeConfiguration<Modulo>
{
    public void Configure(EntityTypeBuilder<Modulo> b)
    {
        b.ToTable("modulos", Esquemas.Seguridad, t =>
            t.HasCheckConstraint("ck_modulos_ambito", ConversoresExtensiones.SoloValores<AmbitoModulo>("ambito")));
        b.Property(m => m.Codigo).HasMaxLength(60);
        b.Property(m => m.Nombre).HasMaxLength(100);
        b.Property(m => m.Icono).HasMaxLength(30);
        b.Property(m => m.Ambito).ComoCodigo();
        b.Property(m => m.AccionesAplicables).HasConversion(new ConversorAcciones()).HasMaxLength(4);
        b.HasIndex(m => m.Codigo).IsUnique().HasFilter(Condiciones.Vigente);
        b.HasOne<Modulo>().WithMany().HasForeignKey(m => m.PadreId);
    }
}

internal sealed class RolModuloConfiguracion : IEntityTypeConfiguration<RolModulo>
{
    public void Configure(EntityTypeBuilder<RolModulo> b)
    {
        b.ToTable("rol_modulo", Esquemas.Seguridad);
        b.HasOne(p => p.Modulo).WithMany().HasForeignKey(p => p.ModuloId);
        b.HasIndex(p => new { p.RolId, p.ModuloId }).IsUnique().HasFilter(Condiciones.Vigente);
    }
}

internal sealed class UsuarioModuloConfiguracion : IEntityTypeConfiguration<UsuarioModulo>
{
    public void Configure(EntityTypeBuilder<UsuarioModulo> b)
    {
        b.ToTable("usuario_modulo", Esquemas.Seguridad);
        b.HasOne(p => p.Modulo).WithMany().HasForeignKey(p => p.ModuloId);
        b.HasIndex(p => new { p.UsuarioId, p.ModuloId }).IsUnique().HasFilter(Condiciones.Vigente);
    }
}

internal sealed class SesionConfiguracion : IEntityTypeConfiguration<Sesion>
{
    public void Configure(EntityTypeBuilder<Sesion> b)
    {
        b.ToTable("sesiones", Esquemas.Seguridad);
        b.Property(s => s.DispositivoId).HasMaxLength(64);
        b.Property(s => s.DispositivoNombre).HasMaxLength(150);
        b.Property(s => s.Ip).HasMaxLength(45);
        b.Property(s => s.AgenteUsuario).HasMaxLength(500);
        b.Property(s => s.MotivoRevocacion).HasMaxLength(200);
        b.HasOne(s => s.Usuario).WithMany().HasForeignKey(s => s.UsuarioId);
        b.HasIndex(s => new { s.UsuarioId, s.ExpiraEn }).HasFilter("revocada_en IS NULL");
    }
}

internal sealed class TokenRefrescoConfiguracion : IEntityTypeConfiguration<TokenRefresco>
{
    public void Configure(EntityTypeBuilder<TokenRefresco> b)
    {
        b.ToTable("tokens_refresco", Esquemas.Seguridad);
        b.Property(t => t.HashToken).HasMaxLength(64);
        b.HasIndex(t => t.HashToken).IsUnique();
        b.HasOne(t => t.Sesion).WithMany().HasForeignKey(t => t.SesionId);
        b.HasOne<TokenRefresco>().WithMany().HasForeignKey(t => t.ReemplazadoPorId);
    }
}

internal sealed class RecuperacionClaveConfiguracion : IEntityTypeConfiguration<RecuperacionClave>
{
    public void Configure(EntityTypeBuilder<RecuperacionClave> b)
    {
        b.ToTable("recuperaciones_clave", Esquemas.Seguridad);
        b.Property(r => r.HashCodigo).HasMaxLength(64);
        b.Property(r => r.Ip).HasMaxLength(45);
        b.Property(r => r.AgenteUsuario).HasMaxLength(500);
        b.HasOne(r => r.Usuario).WithMany().HasForeignKey(r => r.UsuarioId);
        b.HasIndex(r => new { r.UsuarioId, r.FechaCreacion });
    }
}

internal sealed class IntentoAccesoConfiguracion : IEntityTypeConfiguration<IntentoAcceso>
{
    public void Configure(EntityTypeBuilder<IntentoAcceso> b)
    {
        b.ToTable("intentos_acceso", Esquemas.Seguridad, t =>
            t.HasCheckConstraint("ck_intentos_acceso_tipo", ConversoresExtensiones.SoloValores<TipoIntento>("tipo")));
        b.Property(i => i.Tipo).ComoCodigo();
        b.Property(i => i.Valor).HasMaxLength(254);
        b.HasIndex(i => new { i.Tipo, i.Valor }).IsUnique();
    }
}
