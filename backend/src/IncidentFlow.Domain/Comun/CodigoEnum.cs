using System.Text.Json;

namespace IncidentFlow.Domain.Comun;

/// <summary>Convierte enumeraciones a su código en snake_case (EnProceso ⇔ en_proceso), usado en la base y la API.</summary>
public static class CodigoEnum
{
    public static string ACodigo<T>(this T valor) where T : struct, Enum =>
        JsonNamingPolicy.SnakeCaseLower.ConvertName(valor.ToString());

    public static bool TryParse<T>(string? codigo, out T valor) where T : struct, Enum
    {
        var normalizado = codigo?.Trim().ToLowerInvariant().Replace('í', 'i');
        foreach (var candidato in Enum.GetValues<T>())
        {
            if (candidato.ACodigo() == normalizado)
            {
                valor = candidato;
                return true;
            }
        }
        valor = default;
        return false;
    }

    public static T DeCodigo<T>(string codigo) where T : struct, Enum =>
        TryParse<T>(codigo, out var valor)
            ? valor
            : throw new FormatException($"'{codigo}' no es un valor válido de {typeof(T).Name}.");
}
