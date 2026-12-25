using IncidentFlow.Application.Comun;
using IncidentFlow.Application.Configuracion;
using IncidentFlow.Application.Seguridad;
using IncidentFlow.Domain.Comun;
using IncidentFlow.Domain.Excepciones;
using IncidentFlow.Domain.Seguridad;
using IncidentFlow.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace IncidentFlow.Infrastructure.Seguridad;

/// <summary>
/// Bloqueo progresivo: al agotar los intentos se suspende el acceso, y cada suspensión siguiente
/// dura más. Se cuenta por correo (ataques a una cuenta) y por IP (ataques a muchas cuentas).
/// </summary>
internal sealed class LimitadorAcceso(
    IncidentFlowDbContext db, IParametrosSistema parametros, IUsuarioActual actual, TimeProvider reloj, ILogger<LimitadorAcceso> log)
    : ILimitadorAcceso
{
    private static readonly TimeSpan VentanaFallos = TimeSpan.FromHours(24);
    private static readonly TimeSpan VentanaSolicitudes = TimeSpan.FromHours(1);

    private DateTime Ahora => reloj.GetUtcNow().UtcDateTime;

    public async Task ExigirSinBloqueoAsync(string? correo, CancellationToken ct = default)
    {
        var ahora = Ahora;
        var ip = actual.Ip;
        var bloqueo = await db.IntentosAcceso.AsNoTracking()
            .Where(i => i.BloqueadoHasta > ahora
                && ((i.Tipo == TipoIntento.Ip && i.Valor == ip) || (i.Tipo == TipoIntento.Usuario && i.Valor == correo)))
            .OrderByDescending(i => i.BloqueadoHasta)
            .FirstOrDefaultAsync(ct);
        if (bloqueo?.BloqueadoHasta is { } hasta)
            throw new AccesoBloqueadoException(hasta - ahora, bloqueo.Nivel);
    }

    public async Task RegistrarFalloAsync(string? correo, CancellationToken ct = default)
    {
        var ajustes = await parametros.ObtenerAsync(ct);
        if (actual.Ip is { } ip)
            await ContarFalloAsync(TipoIntento.Ip, ip, ajustes.FallosPorIp, ajustes, ct);
        if (correo is not null)
            await ContarFalloAsync(TipoIntento.Usuario, correo, ajustes.FallosPorUsuario, ajustes, ct);
    }

    /// <summary>Reinicia los contadores, pero no el nivel: ese baja solo tras días sin fallos.</summary>
    public async Task RegistrarExitoAsync(string correo, CancellationToken ct = default)
    {
        var ip = actual.Ip;
        await db.IntentosAcceso
            .Where(i => i.Tipo == TipoIntento.Ip && i.Valor == ip)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.Intentos, 0), ct);
        await db.IntentosAcceso
            .Where(i => i.Tipo == TipoIntento.Usuario && i.Valor == correo)
            .ExecuteUpdateAsync(s => s
                .SetProperty(i => i.Intentos, 0)
                .SetProperty(i => i.BloqueadoHasta, (DateTime?)null), ct);
    }

    public async Task<bool> RegistrarSolicitudAsync(CancellationToken ct = default)
    {
        if (actual.Ip is not { } ip)
            return true;
        var ajustes = await parametros.ObtenerAsync(ct);
        await IncrementarAsync(TipoIntento.SolicitudIp, ip, VentanaSolicitudes, ajustes.ReinicioNivelDias, ct);
        return !await db.IntentosAcceso.AnyAsync(
            i => i.Tipo == TipoIntento.SolicitudIp && i.Valor == ip && i.Intentos > ajustes.SolicitudesPorIpHora, ct);
    }

    private async Task ContarFalloAsync(TipoIntento tipo, string valor, int limite, ParametrosSistema ajustes, CancellationToken ct)
    {
        await IncrementarAsync(tipo, valor, VentanaFallos, ajustes.ReinicioNivelDias, ct);

        var contador = await db.IntentosAcceso.AsNoTracking()
            .FirstOrDefaultAsync(i => i.Tipo == tipo && i.Valor == valor && i.Intentos >= limite, ct);
        if (contador is null)
            return;

        var nivel = Math.Min(contador.Nivel + 1, ajustes.SuspensionMinutos.Length);
        var minutos = ajustes.SuspensionMinutos[nivel - 1];
        var hasta = Ahora.AddMinutes(minutos);

        // La condición sobre el nivel hace que solo una de varias peticiones simultáneas lo suba.
        var bloqueados = await db.IntentosAcceso
            .Where(i => i.Id == contador.Id && i.Intentos >= limite && i.Nivel == contador.Nivel)
            .ExecuteUpdateAsync(s => s
                .SetProperty(i => i.Nivel, nivel)
                .SetProperty(i => i.Intentos, 0)
                .SetProperty(i => i.BloqueadoHasta, hasta), ct);
        if (bloqueados == 1)
            log.LogWarning("Acceso suspendido {Minutos} min (nivel {Nivel}) por {Tipo}: {Valor}", minutos, nivel, tipo.ACodigo(), valor);
    }

    /// <summary>Suma un intento de forma atómica, reiniciando la ventana o el nivel si ya vencieron.</summary>
    private async Task IncrementarAsync(TipoIntento tipo, string valor, TimeSpan ventana, int reinicioNivelDias, CancellationToken ct)
    {
        var id = Guid.CreateVersion7();
        var codigo = tipo.ACodigo();
        var ahora = Ahora;
        var inicioVentana = ahora - ventana;
        var limiteNivel = ahora.AddDays(-reinicioNivelDias);
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO seguridad.intentos_acceso AS i
                (id, tipo, valor, intentos, nivel, ventana_inicio, ultimo_fallo_en, fecha_creacion)
            VALUES ({id}, {codigo}, {valor}, 1, 0, {ahora}, {ahora}, {ahora})
            ON CONFLICT (tipo, valor) DO UPDATE SET
                intentos = CASE WHEN i.ventana_inicio <= {inicioVentana} THEN 1 ELSE i.intentos + 1 END,
                nivel = CASE WHEN i.ultimo_fallo_en <= {limiteNivel} THEN 0 ELSE i.nivel END,
                ventana_inicio = CASE WHEN i.ventana_inicio <= {inicioVentana} THEN {ahora} ELSE i.ventana_inicio END,
                ultimo_fallo_en = {ahora}
            """, ct);
    }
}
