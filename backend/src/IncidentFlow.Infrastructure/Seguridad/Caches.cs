using IncidentFlow.Application.Configuracion;
using IncidentFlow.Application.Seguridad;
using IncidentFlow.Domain.Configuracion;
using IncidentFlow.Domain.Seguridad;
using IncidentFlow.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace IncidentFlow.Infrastructure.Seguridad;

/// <summary>
/// Caché que se invalida por versión: una lectura que empezó antes del cambio queda guardada bajo
/// la versión anterior y nadie vuelve a usarla.
/// </summary>
internal sealed class CacheVersionada(IMemoryCache cache)
{
    private static readonly TimeSpan Vigencia = TimeSpan.FromMinutes(1);
    private int _permisos;
    private int _parametros;

    public void InvalidarPermisos() => Interlocked.Increment(ref _permisos);
    public void InvalidarParametros() => Interlocked.Increment(ref _parametros);

    public Task<PermisosUsuario?> PermisosAsync(Guid usuarioId, Func<Task<PermisosUsuario?>> cargar) =>
        LeerAsync(("permisos", Volatile.Read(ref _permisos), usuarioId), cargar);

    public Task<ParametrosSistema?> ParametrosAsync(Func<Task<ParametrosSistema?>> cargar) =>
        LeerAsync(("parametros", Volatile.Read(ref _parametros), Guid.Empty), cargar);

    private async Task<T?> LeerAsync<T>(object clave, Func<Task<T?>> cargar)
    {
        if (cache.TryGetValue(clave, out T? valor))
            return valor;
        valor = await cargar();
        cache.Set(clave, valor, Vigencia);
        return valor;
    }
}

internal sealed class ServicioPermisos(IncidentFlowDbContext db, CacheVersionada cache) : IServicioPermisos
{
    public Task<PermisosUsuario?> ObtenerAsync(Guid usuarioId, CancellationToken ct = default) =>
        cache.PermisosAsync(usuarioId, () => CargarAsync(usuarioId, ct));

    public void Invalidar() => cache.InvalidarPermisos();

    private async Task<PermisosUsuario?> CargarAsync(Guid usuarioId, CancellationToken ct)
    {
        var usuario = await db.Usuarios.AsNoTracking()
            .Include(u => u.Rol).ThenInclude(r => r.Permisos)
            .Include(u => u.Restricciones)
            .AsSplitQuery()
            .FirstOrDefaultAsync(u => u.Id == usuarioId && u.Activo, ct);
        if (usuario is null)
            return null;

        var modulos = await db.Modulos.AsNoTracking().OrderBy(m => m.Posicion).ToListAsync(ct);
        var activos = modulos.Where(m => m.Activo).Select(m => m.Id).ToHashSet();
        var codigos = modulos.ToDictionary(m => m.Id, m => m.Codigo);
        var restricciones = usuario.Restricciones.ToDictionary(r => r.ModuloId, r => r.Acciones);
        var plantilla = usuario.Rol.Permisos.ToDictionary(p => p.ModuloId, p => p.Acciones);

        var vigentes = new Dictionary<string, Accion>();
        var menu = new List<ModuloPerfilDto>();
        foreach (var modulo in modulos)
        {
            // Desactivar un módulo desactiva también sus submódulos.
            if (!modulo.Activo || (modulo.PadreId is { } padre && !activos.Contains(padre)))
                continue;
            var acciones = PermisoEfectivo.Calcular(
                plantilla.GetValueOrDefault(modulo.Id),
                restricciones.TryGetValue(modulo.Id, out var limite) ? limite : null);
            if (acciones == Accion.Ninguna)
                continue;
            vigentes[modulo.Codigo] = acciones;
            if (modulo.VisibleEnMenu)
                menu.Add(new ModuloPerfilDto(
                    modulo.Codigo, modulo.Nombre, modulo.Icono, modulo.PadreId is { } id ? codigos[id] : null, modulo.Posicion));
        }
        return new PermisosUsuario(usuario.Id, usuario.Rol, usuario.DebeCambiarClave, vigentes, menu);
    }
}

internal sealed class ParametrosSistemaCache(IncidentFlowDbContext db, CacheVersionada cache) : IParametrosSistema
{
    public async Task<ParametrosSistema> ObtenerAsync(CancellationToken ct = default) =>
        (await cache.ParametrosAsync(async () => await CargarAsync(ct)))!;

    public void Invalidar() => cache.InvalidarParametros();

    private async Task<ParametrosSistema> CargarAsync(CancellationToken ct)
    {
        var valores = await db.Parametros.AsNoTracking().ToDictionaryAsync(p => p.Clave, p => p.ComoEnteros(), ct);
        int Entero(string clave) => valores[clave][0];
        return new ParametrosSistema(
            Entero(ClavesParametro.FallosPorUsuario),
            Entero(ClavesParametro.FallosPorIp),
            valores[ClavesParametro.SuspensionMinutos],
            Entero(ClavesParametro.ReinicioNivelDias),
            Entero(ClavesParametro.SolicitudesPorIpHora),
            TimeSpan.FromMinutes(Entero(ClavesParametro.TokenAccesoMinutos)),
            TimeSpan.FromDays(Entero(ClavesParametro.DuracionDias)),
            Entero(ClavesParametro.MaximoPorUsuario),
            Entero(ClavesParametro.ClaveTemporalHoras),
            Entero(ClavesParametro.CodigoMinutos),
            Entero(ClavesParametro.CodigoIntentos));
    }
}

/// <summary>Comprueba en cada petición que la sesión del token siga abierta.</summary>
internal sealed class ValidadorSesiones(IncidentFlowDbContext db, IMemoryCache cache, TimeProvider reloj) : IValidadorSesiones
{
    private static readonly TimeSpan Vigencia = TimeSpan.FromSeconds(15);

    public async Task<bool> EstaActivaAsync(Guid sesionId, Guid usuarioId, CancellationToken ct = default)
    {
        if (cache.TryGetValue(Clave(sesionId), out bool activa))
            return activa;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        activa = await db.Sesiones.AnyAsync(
            s => s.Id == sesionId && s.UsuarioId == usuarioId && s.RevocadaEn == null && s.ExpiraEn > ahora, ct);
        cache.Set(Clave(sesionId), activa, Vigencia);
        return activa;
    }

    public void Invalidar(Guid sesionId) => cache.Set(Clave(sesionId), false, TimeSpan.FromMinutes(5));

    private static object Clave(Guid sesionId) => ("sesion", sesionId);
}
