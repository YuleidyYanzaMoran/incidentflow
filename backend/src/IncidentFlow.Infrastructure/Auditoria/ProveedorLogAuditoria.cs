using IncidentFlow.Infrastructure.Seguridad;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace IncidentFlow.Infrastructure.Auditoria;

/// <summary>Copia a la auditoría las advertencias y errores que la aplicación escribe en su log.</summary>
[ProviderAlias("Auditoria")]
internal sealed class ProveedorLogAuditoria(CanalEventos canal, IHttpContextAccessor contexto, TimeProvider reloj) : ILoggerProvider
{
    public ILogger CreateLogger(string categoria) => new LogAuditoria(categoria, canal, contexto, reloj);

    public void Dispose() { }

    private sealed class LogAuditoria(string categoria, CanalEventos canal, IHttpContextAccessor contexto, TimeProvider reloj) : ILogger
    {
        /// <summary>
        /// Se excluye la propia auditoría: si su base cae, cada error generaría otro evento sin fin.
        /// </summary>
        private readonly bool _incluida =
            categoria.StartsWith("IncidentFlow.", StringComparison.Ordinal)
            && !categoria.StartsWith("IncidentFlow.Infrastructure.Auditoria", StringComparison.Ordinal);

        public IDisposable? BeginScope<TState>(TState estado) where TState : notnull => null;

        public bool IsEnabled(LogLevel nivel) => _incluida && nivel is >= LogLevel.Warning and < LogLevel.None;

        public void Log<TState>(LogLevel nivel, EventId id, TState estado, Exception? error, Func<TState, Exception?, string> formato)
        {
            if (!IsEnabled(nivel))
                return;
            var actual = new UsuarioActual(contexto);
            canal.Publicar(new Evento
            {
                TrazaId = actual.TrazaId,
                Categoria = CategoriaEvento.Error,
                Nivel = nivel == LogLevel.Warning ? NivelEvento.Advertencia : NivelEvento.Error,
                Mensaje = CanalEventos.Recortar(formato(estado, error), 1000),
                Detalle = error?.ToString(),
                UsuarioId = actual.UsuarioId,
                Correo = actual.Correo,
                Ip = actual.Ip,
                Fecha = reloj.GetUtcNow().UtcDateTime,
            });
        }
    }
}
