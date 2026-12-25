using IncidentFlow.Domain.Excepciones;
using IncidentFlow.Infrastructure.Seguridad;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace IncidentFlow.Api.Http;

/// <summary>Convierte cualquier excepción en una respuesta ProblemDetails, sin filtrar detalles internos.</summary>
public sealed class ManejadorErrores(IProblemDetailsService problemas, ILogger<ManejadorErrores> log) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception error, CancellationToken ct)
    {
        if (error is OperationCanceledException && http.RequestAborted.IsCancellationRequested)
        {
            http.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
            return true;
        }

        var problema = Describir(error);
        if (problema.Status == StatusCodes.Status500InternalServerError)
            log.LogError(error, "Error no controlado en {Metodo} {Ruta}", http.Request.Method, http.Request.Path.Value);
        if (error is AccesoBloqueadoException bloqueo)
            http.Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(bloqueo.Restante.TotalSeconds)).ToString();

        http.Response.StatusCode = problema.Status!.Value;
        return await problemas.TryWriteAsync(new ProblemDetailsContext { HttpContext = http, ProblemDetails = problema, Exception = error });
    }

    private static ProblemDetails Describir(Exception error)
    {
        var estado = error switch
        {
            ValidacionException => StatusCodes.Status400BadRequest,
            NoAutenticadoException => StatusCodes.Status401Unauthorized,
            AccesoDenegadoException => StatusCodes.Status403Forbidden,
            NoEncontradoException => StatusCodes.Status404NotFound,
            ReglaNegocioException => StatusCodes.Status409Conflict,
            AccesoBloqueadoException => StatusCodes.Status429TooManyRequests,
            BadHttpRequestException peticion => peticion.StatusCode,
            _ => StatusCodes.Status500InternalServerError,
        };
        var problema = new ProblemDetails { Status = estado };
        if (error is ExcepcionDominio dominio)
        {
            problema.Detail = dominio.Message;
            problema.Extensions["codigo"] = dominio.Codigo;
        }
        return problema;
    }
}

public static class RespuestasError
{
    /// <summary>Completa todo ProblemDetails con título en español, código y traza.</summary>
    public static void Completar(ProblemDetailsContext contexto)
    {
        var problema = contexto.ProblemDetails;
        var (titulo, codigo) = (problema.Status ?? contexto.HttpContext.Response.StatusCode) switch
        {
            400 => ("Los datos enviados no son válidos.", "DATO_INVALIDO"),
            401 => ("Debe iniciar sesión.", "NO_AUTENTICADO"),
            403 => ("No tiene acceso a este recurso.", "ACCESO_DENEGADO"),
            404 => ("No se encontró el recurso.", "NO_ENCONTRADO"),
            405 => ("Método no permitido.", "METODO_NO_PERMITIDO"),
            409 => ("La operación no se puede realizar.", "REGLA_NEGOCIO"),
            413 => ("El contenido enviado es demasiado grande.", "CONTENIDO_EXCESIVO"),
            415 => ("El contenido debe enviarse como JSON.", "FORMATO_NO_SOPORTADO"),
            429 => ("Demasiados intentos.", "DEMASIADOS_INTENTOS"),
            >= 500 => ("Ocurrió un error inesperado.", "ERROR_INTERNO"),
            _ => ("No se pudo procesar la petición.", "PETICION_INVALIDA"),
        };
        problema.Title = titulo;
        problema.Type = null;
        problema.Extensions.Remove("traceId");
        problema.Extensions.TryAdd("codigo", codigo);
        problema.Extensions["traza_id"] = contexto.HttpContext.Items[UsuarioActual.ItemTraza];
    }

    /// <summary>JSON o parámetros con un formato que no se pudo leer.</summary>
    public static IActionResult DatosIlegibles(ActionContext contexto)
    {
        var campos = contexto.ModelState.Where(e => e.Value?.Errors.Count > 0)
            .Select(e => e.Key.TrimStart('$', '.')).Where(c => c.Length > 0).Distinct().ToList();
        throw new ValidacionException(campos.Count == 0
            ? "El cuerpo de la petición falta o no es un JSON válido."
            : $"Hay datos con un formato no válido: {string.Join(", ", campos)}.");
    }
}
