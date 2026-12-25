using System.Net;
using System.Threading.Channels;
using IncidentFlow.Application.Seguridad;
using IncidentFlow.Domain.Seguridad;
using IncidentFlow.Domain.Sistema;
using IncidentFlow.Infrastructure.Persistencia;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace IncidentFlow.Infrastructure.Correo;

public sealed class OpcionesSmtp
{
    public const string Seccion = "Smtp";
    public string Host { get; set; } = string.Empty;
    public int Puerto { get; set; } = 587;

    /// <summary>starttls (puerto 587), ssl (puerto 465) o ninguna (solo para el buzón local de DEV).</summary>
    public string Seguridad { get; set; } = "starttls";
    public string Usuario { get; set; } = string.Empty;
    public string Clave { get; set; } = string.Empty;
    public string Remitente { get; set; } = string.Empty;
    public string NombreRemitente { get; set; } = "IncidentFlow";

    public SecureSocketOptions Opcion() => Seguridad.Trim().ToLowerInvariant() switch
    {
        "starttls" => SecureSocketOptions.StartTls,
        "ssl" => SecureSocketOptions.SslOnConnect,
        "ninguna" => SecureSocketOptions.None,
        _ => throw new InvalidOperationException("Smtp:Seguridad debe ser starttls, ssl o ninguna."),
    };
}

/// <summary>
/// Mensaje en espera. Vive solo en memoria porque puede llevar una clave o un código. Es una clase
/// y no un record para que su contenido no aparezca si alguien la escribe en un log.
/// </summary>
internal sealed class CorreoSaliente(Guid usuarioId, string destinatario, string tipo, string asunto, string html)
{
    public Guid UsuarioId { get; } = usuarioId;
    public string Destinatario { get; } = destinatario;
    public string Tipo { get; } = tipo;
    public string Asunto { get; } = asunto;
    public string Html { get; } = html;
}

internal sealed class ColaCorreos
{
    private readonly Channel<CorreoSaliente> _canal = Channel.CreateUnbounded<CorreoSaliente>(
        new UnboundedChannelOptions { SingleReader = true });

    public ChannelReader<CorreoSaliente> Lector => _canal.Reader;
    public void Encolar(CorreoSaliente correo) => _canal.Writer.TryWrite(correo);
}

internal sealed class NotificadorCorreo(ColaCorreos cola) : INotificadorCorreo
{
    public void ClaveTemporal(Usuario usuario, string clave, bool esRestablecimiento, int horasVigencia) => Encolar(
        usuario,
        esRestablecimiento ? "restablecimiento_clave" : "bienvenida",
        esRestablecimiento ? "Su contraseña fue restablecida" : "Bienvenido a IncidentFlow",
        $"""
        <p>{(esRestablecimiento ? "Se restableció la contraseña de su cuenta." : "Se creó su cuenta en IncidentFlow.")}</p>
        <p>Usuario: <strong>{Html(usuario.Correo)}</strong><br>
        Contraseña temporal: <strong style="font-family:monospace">{Html(clave)}</strong></p>
        <p>Vence en {horasVigencia} horas. Al entrar deberá elegir una contraseña nueva.</p>
        """);

    public void CodigoRecuperacion(Usuario usuario, string codigo, int minutosVigencia) => Encolar(
        usuario,
        "codigo_recuperacion",
        "Código para recuperar su contraseña",
        $"""
        <p>Su código de verificación es:</p>
        <p style="font-size:28px;letter-spacing:6px;font-family:monospace"><strong>{Html(codigo)}</strong></p>
        <p>Vence en {minutosVigencia} minutos. Si no lo solicitó, ignore este mensaje: su contraseña no cambió.</p>
        """);

    public void ClaveCambiada(Usuario usuario) => Encolar(
        usuario,
        "clave_cambiada",
        "Su contraseña cambió",
        "<p>La contraseña de su cuenta acaba de cambiar.</p><p>Si no fue usted, avise de inmediato a un administrador.</p>");

    private void Encolar(Usuario usuario, string tipo, string asunto, string contenido) =>
        cola.Encolar(new CorreoSaliente(usuario.Id, usuario.Correo, tipo, asunto, $"""
            <!DOCTYPE html>
            <html lang="es"><body style="font-family:Arial,sans-serif;color:#1f2937;max-width:560px;margin:auto">
            <h2>{Html(asunto)}</h2>
            <p>Hola, {Html(usuario.Nombre)}:</p>
            {contenido}
            <p style="color:#6b7280;font-size:12px">Mensaje automático de IncidentFlow. No responda a este correo.</p>
            </body></html>
            """));

    private static string Html(string texto) => WebUtility.HtmlEncode(texto);
}

/// <summary>Envía los correos en segundo plano y registra el resultado, nunca el contenido.</summary>
internal sealed class EnviadorCorreos(
    ColaCorreos cola, IOptions<OpcionesSmtp> opciones, IServiceScopeFactory ambitos, TimeProvider reloj, ILogger<EnviadorCorreos> log)
    : BackgroundService
{
    private const int Intentos = 3;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        try
        {
            await foreach (var correo in cola.Lector.ReadAllAsync(ct))
                await RegistrarAsync(correo, await EnviarConReintentosAsync(correo, ct), ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Apagado. Quien no reciba su clave puede usar la recuperación.
        }
    }

    /// <summary>Devuelve null si se envió, o el motivo del fallo.</summary>
    private async Task<string?> EnviarConReintentosAsync(CorreoSaliente correo, CancellationToken ct)
    {
        if (opciones.Value.Host.Length == 0)
        {
            log.LogWarning("No se envió el correo '{Tipo}': falta configurar SMTP_HOST.", correo.Tipo);
            return "SMTP sin configurar";
        }

        for (var intento = 1; ; intento++)
        {
            try
            {
                await EnviarAsync(correo, ct);
                return null;
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                if (intento == Intentos)
                {
                    log.LogError(ex, "No se pudo enviar el correo '{Tipo}' tras {Intentos} intentos.", correo.Tipo, Intentos);
                    return ex.Message;
                }
                await Task.Delay(TimeSpan.FromSeconds(5 * intento), reloj, ct);
            }
        }
    }

    private async Task EnviarAsync(CorreoSaliente correo, CancellationToken ct)
    {
        var smtp = opciones.Value;
        using var mensaje = new MimeMessage();
        mensaje.From.Add(new MailboxAddress(smtp.NombreRemitente, smtp.Remitente));
        mensaje.To.Add(MailboxAddress.Parse(correo.Destinatario));
        mensaje.Subject = correo.Asunto;
        mensaje.Body = new BodyBuilder { HtmlBody = correo.Html }.ToMessageBody();

        using var cliente = new SmtpClient { Timeout = 20_000 };
        await cliente.ConnectAsync(smtp.Host, smtp.Puerto, smtp.Opcion(), ct);
        if (smtp.Usuario.Length > 0)
            await cliente.AuthenticateAsync(smtp.Usuario, smtp.Clave, ct);
        await cliente.SendAsync(mensaje, ct);
        await cliente.DisconnectAsync(true, ct);
    }

    private async Task RegistrarAsync(CorreoSaliente correo, string? error, CancellationToken ct)
    {
        try
        {
            await using var ambito = ambitos.CreateAsyncScope();
            var db = ambito.ServiceProvider.GetRequiredService<IncidentFlowDbContext>();
            db.CorreosEnviados.Add(new CorreoEnviado(
                correo.UsuarioId, correo.Destinatario, correo.Tipo,
                error is null ? EstadoCorreo.Enviado : EstadoCorreo.Fallido,
                error is { Length: > 500 } ? error[..500] : error));
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "No se pudo registrar el resultado del correo '{Tipo}'.", correo.Tipo);
        }
    }
}
