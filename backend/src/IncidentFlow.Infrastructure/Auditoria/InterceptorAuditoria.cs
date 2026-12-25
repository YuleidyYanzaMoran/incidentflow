using System.Text.Json;
using IncidentFlow.Application.Comun;
using IncidentFlow.Domain.Comun;
using IncidentFlow.Domain.Incidencias;
using IncidentFlow.Domain.Seguridad;
using IncidentFlow.Domain.Sistema;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;

namespace IncidentFlow.Infrastructure.Auditoria;

/// <summary>
/// Registra cada alta, modificación y borrado lógico en auditoria_pendiente, dentro de la misma
/// transacción que el cambio. Debe ejecutarse después de <see cref="Persistencia.InterceptorEntidades"/>.
/// </summary>
public sealed class InterceptorAuditoria(IUsuarioActual actual, TimeProvider reloj) : SaveChangesInterceptor
{
    /// <summary>Tablas técnicas o que ya son un registro en sí mismas.</summary>
    private static readonly HashSet<Type> Excluidas =
    [
        typeof(AuditoriaPendiente), typeof(CorreoEnviado), typeof(HistorialCambio), typeof(TokenRefresco), typeof(IntentoAcceso),
    ];

    /// <summary>Propiedades que cambian con el uso normal y no aportan a la traza.</summary>
    private static readonly HashSet<string> SinInteres = new(StringComparer.Ordinal)
    {
        "Version", nameof(EntidadEliminable.FechaActualizacion), nameof(Sesion.UltimoUso), nameof(Sesion.ExpiraEn),
    };

    public override InterceptionResult<int> SavingChanges(DbContextEventData datos, InterceptionResult<int> resultado)
    {
        Registrar(datos.Context);
        return base.SavingChanges(datos, resultado);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData datos, InterceptionResult<int> resultado, CancellationToken ct = default)
    {
        Registrar(datos.Context);
        return base.SavingChangesAsync(datos, resultado, ct);
    }

    private void Registrar(DbContext? contexto)
    {
        if (contexto is null)
            return;
        var pendientes = contexto.ChangeTracker.Entries<Entidad>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified && !Excluidas.Contains(e.Metadata.ClrType))
            .Select(Describir)
            .OfType<CambioAuditado>()
            .Select(c => new AuditoriaPendiente(c.TrazaId, JsonSerializer.Serialize(c)))
            .ToList();
        contexto.AddRange(pendientes);
    }

    private CambioAuditado? Describir(EntityEntry<Entidad> entrada)
    {
        var esAlta = entrada.State == EntityState.Added;
        var propiedades = entrada.Properties
            .Where(p => !SinInteres.Contains(p.Metadata.Name))
            .Where(p => esAlta ? p.Metadata.ValueGenerated == ValueGenerated.Never : p.IsModified)
            .ToList();
        if (propiedades.Count == 0)
            return null;

        var seElimino = !esAlta && propiedades.Any(p =>
            p.Metadata.Name == nameof(EntidadEliminable.EliminadoEn) && p.CurrentValue is not null);

        return new CambioAuditado
        {
            TrazaId = actual.TrazaId,
            Esquema = entrada.Metadata.GetSchema() ?? string.Empty,
            Tabla = entrada.Metadata.GetTableName() ?? entrada.Metadata.ClrType.Name,
            RegistroId = entrada.Entity.Id,
            Accion = esAlta ? "CREAR" : seElimino ? "ELIMINAR" : "MODIFICAR",
            ValoresAntes = esAlta ? null : Serializar(propiedades, p => p.OriginalValue),
            ValoresDespues = Serializar(propiedades, p => p.CurrentValue),
            UsuarioId = actual.UsuarioId,
            Correo = actual.Correo,
            Ip = actual.Ip,
            Fecha = reloj.GetUtcNow().UtcDateTime,
        };
    }

    private static string Serializar(IEnumerable<PropertyEntry> propiedades, Func<PropertyEntry, object?> valor) =>
        JsonSerializer.Serialize(propiedades.ToDictionary(p => p.Metadata.GetColumnName(), p => Convertir(p.Metadata, valor(p))));

    /// <summary>El valor tal como queda en la base (las enumeraciones, como texto).</summary>
    private static object? Convertir(IProperty propiedad, object? valor)
    {
        if (valor is null)
            return null;
        if (DatosSensibles.Propiedades.Contains(propiedad.Name))
            return DatosSensibles.Marca;
        return propiedad.GetTypeMapping().Converter is { } conversor ? conversor.ConvertToProvider(valor) : valor;
    }
}
