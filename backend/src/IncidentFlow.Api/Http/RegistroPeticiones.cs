using System.Diagnostics;
using System.Text;
using IncidentFlow.Infrastructure.Auditoria;
using IncidentFlow.Infrastructure.Seguridad;

namespace IncidentFlow.Api.Http;

/// <summary>Asigna una traza a cada petición y la registra en la auditoría, con el cuerpo redactado.</summary>
public sealed class RegistroPeticiones(
    RequestDelegate siguiente, CanalEventos canal, IHttpContextAccessor contexto, TimeProvider reloj)
{
    private const int MaximoLeido = 64 * 1024;
    private const int MaximoGuardado = 8 * 1024;

    public async Task InvokeAsync(HttpContext http)
    {
        var traza = Guid.CreateVersion7();
        http.Items[UsuarioActual.ItemTraza] = traza;
        http.Response.Headers["X-Traza-Id"] = traza.ToString();

        if (!http.Request.Path.StartsWithSegments("/api"))
        {
            await siguiente(http);
            return;
        }

        var inicio = Stopwatch.GetTimestamp();
        var cuerpo = await LeerCuerpoAsync(http.Request);
        try
        {
            await siguiente(http);
        }
        finally
        {
            Registrar(http, traza, cuerpo, Stopwatch.GetElapsedTime(inicio));
        }
    }

    private void Registrar(HttpContext http, Guid traza, string? cuerpo, TimeSpan duracion)
    {
        var actual = new UsuarioActual(contexto);
        var estado = http.Response.StatusCode;
        var ruta = CanalEventos.Recortar(http.Request.Path.Value ?? "/", 500);
        canal.Publicar(new Evento
        {
            TrazaId = traza,
            Categoria = CategoriaEvento.Peticion,
            Nivel = estado >= 500 ? NivelEvento.Error : estado >= 400 ? NivelEvento.Advertencia : NivelEvento.Info,
            Mensaje = CanalEventos.Recortar($"{http.Request.Method} {ruta} → {estado}", 1000),
            Metodo = CanalEventos.Recortar(http.Request.Method, 10),
            Ruta = ruta,
            CodigoEstado = estado,
            DuracionMs = (long)duracion.TotalMilliseconds,
            CuerpoPeticion = cuerpo,
            UsuarioId = actual.UsuarioId,
            Correo = actual.Correo,
            Ip = actual.Ip,
            Fecha = reloj.GetUtcNow().UtcDateTime,
        });
    }

    private static async Task<string?> LeerCuerpoAsync(HttpRequest peticion)
    {
        if (!peticion.HasJsonContentType() || peticion.ContentLength is not (> 0 and <= MaximoLeido))
            return null;
        peticion.EnableBuffering();
        using var lector = new StreamReader(peticion.Body, Encoding.UTF8, leaveOpen: true);
        var texto = await lector.ReadToEndAsync(peticion.HttpContext.RequestAborted);
        peticion.Body.Position = 0;
        // PostgreSQL no admite el carácter nulo en un texto.
        return DatosSensibles.Redactar(texto)?.Replace("\0", "") is { } redactado
            ? CanalEventos.Recortar(redactado, MaximoGuardado)
            : null;
    }
}
