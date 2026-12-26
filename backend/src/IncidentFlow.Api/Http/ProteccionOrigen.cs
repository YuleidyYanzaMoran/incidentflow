using IncidentFlow.Domain.Excepciones;

namespace IncidentFlow.Api.Http;

/// <summary>
/// Rechaza las peticiones que modifican datos si las envía otra página (CSRF): el navegador adjunta
/// las cookies de sesión por su cuenta. SameSite no basta, porque no distingue puertos ni subdominios.
/// La protección integrada de ASP.NET Core solo rechaza formularios, no peticiones JSON.
/// </summary>
public sealed class ProteccionOrigen(RequestDelegate siguiente)
{
    public Task InvokeAsync(HttpContext http) =>
        EsConfiable(http.Request)
            ? siguiente(http)
            : throw new AccesoDenegadoException("La petición viene de otro sitio y fue rechazada.", "ORIGEN_NO_PERMITIDO");

    private static bool EsConfiable(HttpRequest peticion)
    {
        if (HttpMethods.IsGet(peticion.Method) || HttpMethods.IsHead(peticion.Method) || HttpMethods.IsOptions(peticion.Method))
            return true;

        var sitio = peticion.Headers["Sec-Fetch-Site"].ToString();
        if (sitio.Length > 0)
            return sitio is "same-origin" or "none";

        // Navegadores antiguos. Se compara sin el puerto, que Nginx no transmite.
        var origen = peticion.Headers.Origin.ToString();
        // Sin ninguna de las dos cabeceras no es un navegador (curl, Postman, JMeter): no hay CSRF posible.
        return origen.Length == 0
            || (Uri.TryCreate(origen, UriKind.Absolute, out var uri)
                && string.Equals(uri.Host, peticion.Host.Host, StringComparison.OrdinalIgnoreCase));
    }
}
