using System.Text.Json;
using System.Text.Json.Nodes;

namespace IncidentFlow.Infrastructure.Auditoria;

/// <summary>Oculta contraseñas, tokens y códigos antes de guardar cualquier dato en la auditoría.</summary>
public static class DatosSensibles
{
    public const string Marca = "***";

    /// <summary>Propiedades de entidades cuyo cambio se registra, pero no su valor.</summary>
    public static readonly HashSet<string> Propiedades = new(StringComparer.Ordinal)
    {
        "HashContrasena", "HashToken", "HashCodigo",
    };

    private static readonly HashSet<string> ClavesJson = new(StringComparer.OrdinalIgnoreCase)
    {
        "clave", "clave_actual", "clave_nueva", "contrasena", "password", "codigo", "token", "token_acceso", "token_refresco",
    };

    /// <summary>JSON con los valores sensibles ocultos, o null si el texto no es JSON válido.</summary>
    public static string? Redactar(string json)
    {
        try
        {
            var nodo = JsonNode.Parse(json);
            Redactar(nodo);
            return nodo?.ToJsonString();
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException)
        {
            // Lo que no se puede interpretar no se guarda: podría contener una contraseña.
            return null;
        }
    }

    private static void Redactar(JsonNode? nodo)
    {
        if (nodo is JsonObject objeto)
        {
            foreach (var (clave, valor) in objeto.ToList())
            {
                if (ClavesJson.Contains(clave))
                    objeto[clave] = Marca;
                else
                    Redactar(valor);
            }
        }
        else if (nodo is JsonArray lista)
        {
            foreach (var elemento in lista)
                Redactar(elemento);
        }
    }
}
