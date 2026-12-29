using IncidentFlow.Application.Seguridad;

namespace IncidentFlow.Api.Autorizacion;

/// <summary>Los dos tokens viajan solo en cookies que JavaScript no puede leer: nunca van en el cuerpo de una respuesta.</summary>
public static class CookiesSesion
{
    public const string Acceso = "incidentflow_acceso";
    private const string Refresco = "incidentflow_refresco";
    private const string RutaAcceso = "/api";
    private const string RutaRefresco = "/api/auth";

    public static string? TokenRefresco(HttpRequest peticion) => peticion.Cookies[Refresco];

    public static void Entregar(HttpResponse respuesta, TokensEmitidos tokens)
    {
        respuesta.Cookies.Append(Acceso, tokens.TokenAcceso, Opciones(RutaAcceso, tokens.TokenAccesoExpira));
        respuesta.Cookies.Append(Refresco, tokens.TokenRefresco, Opciones(RutaRefresco, tokens.TokenRefrescoExpira));
        respuesta.Headers.CacheControl = "no-store";
    }

    public static void Borrar(HttpResponse respuesta)
    {
        respuesta.Cookies.Delete(Acceso, Opciones(RutaAcceso, null));
        respuesta.Cookies.Delete(Refresco, Opciones(RutaRefresco, null));
    }

    private static CookieOptions Opciones(string ruta, DateTime? expira) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = ruta,
        Expires = expira,
        IsEssential = true,
    };
}
