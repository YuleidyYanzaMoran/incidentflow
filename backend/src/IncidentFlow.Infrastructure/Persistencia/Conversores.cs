using IncidentFlow.Domain.Comun;
using IncidentFlow.Domain.Seguridad;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace IncidentFlow.Infrastructure.Persistencia;

/// <summary>Guarda una enumeración como texto en snake_case.</summary>
public sealed class ConversorEnum<T>() : ValueConverter<T, string>(v => v.ACodigo(), v => CodigoEnum.DeCodigo<T>(v))
    where T : struct, Enum;

/// <summary>Guarda un conjunto de acciones como texto, por ejemplo "LEAD".</summary>
public sealed class ConversorAcciones() : ValueConverter<Accion, string>(v => v.ATexto(), v => AccionTexto.DeTexto(v));

public static class ConversoresExtensiones
{
    public static PropertyBuilder<T> ComoCodigo<T>(this PropertyBuilder<T> propiedad) where T : struct, Enum =>
        propiedad.HasConversion(new ConversorEnum<T>()).HasMaxLength(30);

    /// <summary>Condición SQL que limita la columna a los valores de la enumeración.</summary>
    public static string SoloValores<T>(string columna) where T : struct, Enum =>
        $"{columna} IN ({string.Join(", ", Enum.GetValues<T>().Select(v => $"'{v.ACodigo()}'"))})";
}
