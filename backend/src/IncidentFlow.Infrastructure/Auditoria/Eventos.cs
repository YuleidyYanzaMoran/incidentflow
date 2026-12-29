using System.Threading.Channels;
using IncidentFlow.Application.Comun;
using IncidentFlow.Application.Seguridad;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace IncidentFlow.Infrastructure.Auditoria;

/// <summary>
/// Cola en memoria de eventos. Nunca bloquea a quien escribe: si se llena, descarta lo nuevo.
/// </summary>
public sealed class CanalEventos
{
    private readonly Channel<Evento> _canal = Channel.CreateBounded<Evento>(
        new BoundedChannelOptions(10_000) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });

    public ChannelReader<Evento> Lector => _canal.Reader;

    public void Publicar(Evento evento) => _canal.Writer.TryWrite(evento);

    public static string Recortar(string texto, int maximo) => texto.Length <= maximo ? texto : texto[..maximo];
}

/// <summary>Guarda los eventos por lotes. Es de mejor esfuerzo: un lote que falla se pierde.</summary>
internal sealed class EscritorEventos(CanalEventos canal, IServiceScopeFactory ambitos, ILogger<EscritorEventos> log) : BackgroundService
{
    private const int TamanoLote = 100;
    private static readonly TimeSpan Agrupacion = TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        try
        {
            while (await canal.Lector.WaitToReadAsync(ct))
            {
                await Task.Delay(Agrupacion, ct);
                await EscribirPendientesAsync();
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Apagado: StopAsync escribe lo que quede.
        }
    }

    public override async Task StopAsync(CancellationToken ct)
    {
        await base.StopAsync(ct);
        await EscribirPendientesAsync();
    }

    private async Task EscribirPendientesAsync()
    {
        var lote = new List<Evento>(TamanoLote);
        do
        {
            lote.Clear();
            while (lote.Count < TamanoLote && canal.Lector.TryRead(out var evento))
                lote.Add(evento);
            if (lote.Count == 0)
                return;

            try
            {
                await using var ambito = ambitos.CreateAsyncScope();
                var db = ambito.ServiceProvider.GetRequiredService<AuditoriaDbContext>();
                db.Eventos.AddRange(lote);
                await db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                log.LogError(ex, "Se perdieron {Cantidad} eventos: la base de auditoría no respondió.", lote.Count);
            }
        }
        while (lote.Count == TamanoLote);
    }
}

internal sealed class RegistroEventos(CanalEventos canal, IUsuarioActual actual, TimeProvider reloj) : IRegistroEventos
{
    public void Acceso(string mensaje, bool exitoso, Guid? usuarioId = null, string? correo = null) =>
        Publicar(CategoriaEvento.Acceso, exitoso ? NivelEvento.Info : NivelEvento.Advertencia, mensaje, usuarioId, correo);

    public void Consulta(string mensaje) => Publicar(CategoriaEvento.Consulta, NivelEvento.Info, mensaje, null, null);

    private void Publicar(CategoriaEvento categoria, NivelEvento nivel, string mensaje, Guid? usuarioId, string? correo) =>
        canal.Publicar(new Evento
        {
            TrazaId = actual.TrazaId,
            Categoria = categoria,
            Nivel = nivel,
            Mensaje = CanalEventos.Recortar(mensaje, 1000),
            UsuarioId = usuarioId ?? actual.UsuarioId,
            Correo = correo ?? actual.Correo,
            Ip = actual.Ip,
            Fecha = reloj.GetUtcNow().UtcDateTime,
        });
}
