using IncidentFlow.Application.Comun;
using IncidentFlow.Domain.Excepciones;
using IncidentFlow.Domain.Seguridad;

namespace IncidentFlow.Application.Seguridad;

/// <summary>Sesiones por dispositivo: cerrar una invalida sus tokens de inmediato.</summary>
public sealed class ServicioSesiones(
    IRepositorioSesiones repositorio,
    IValidadorSesiones validador,
    IUnidadDeTrabajo unidad,
    IUsuarioActual actual,
    TimeProvider reloj)
{
    /// <summary>
    /// Abre una sesión. Reemplaza la anterior del mismo dispositivo y, si se supera el máximo,
    /// cierra las de uso más antiguo.
    /// </summary>
    public async Task<Sesion> AbrirAsync(
        Guid usuarioId, string? dispositivoId, string? dispositivoNombre, DateTime expira, int maximo, CancellationToken ct)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        dispositivoId = Recortar(dispositivoId, 64);
        var activas = await repositorio.ActivasAsync(usuarioId, ahora, ct);
        var cerradas = new List<Sesion>();

        if (dispositivoId is not null)
        {
            foreach (var previa in activas.Where(s => s.DispositivoId == dispositivoId))
            {
                previa.Revocar(ahora, "Nuevo inicio de sesión en el mismo dispositivo");
                cerradas.Add(previa);
            }
        }

        var restantes = activas.Except(cerradas).OrderBy(s => s.UltimoUso).ToList();
        foreach (var antigua in restantes.Take(Math.Max(0, restantes.Count - (maximo - 1))))
        {
            antigua.Revocar(ahora, "Se alcanzó el máximo de dispositivos conectados");
            cerradas.Add(antigua);
        }

        var sesion = new Sesion(
            usuarioId, dispositivoId, Recortar(dispositivoNombre, 150), actual.Ip, Recortar(actual.AgenteUsuario, 500), ahora, expira);
        repositorio.Agregar(sesion);
        await unidad.GuardarAsync(ct);
        cerradas.ForEach(s => validador.Invalidar(s.Id));
        return sesion;
    }

    public async Task RevocarAsync(Sesion sesion, string motivo, CancellationToken ct)
    {
        sesion.Revocar(reloj.GetUtcNow().UtcDateTime, motivo);
        await unidad.GuardarAsync(ct);
        validador.Invalidar(sesion.Id);
    }

    /// <summary>Cierra las sesiones del usuario y guarda, en la misma operación, los cambios pendientes.</summary>
    public async Task RevocarTodasAsync(Guid usuarioId, string motivo, Guid? excepto, CancellationToken ct)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var sesiones = (await repositorio.ActivasAsync(usuarioId, ahora, ct)).Where(s => s.Id != excepto).ToList();
        sesiones.ForEach(s => s.Revocar(ahora, motivo));
        await unidad.GuardarAsync(ct);
        sesiones.ForEach(s => validador.Invalidar(s.Id));
    }

    public async Task<IReadOnlyList<SesionDto>> ListarPropiasAsync(CancellationToken ct)
    {
        var sesiones = await repositorio.ActivasAsync(actual.ExigirId(), reloj.GetUtcNow().UtcDateTime, ct);
        return [.. sesiones
            .OrderByDescending(s => s.Id == actual.SesionId).ThenByDescending(s => s.UltimoUso)
            .Select(s => new SesionDto(
                s.Id, s.DispositivoNombre, s.Ip, s.AgenteUsuario, s.FechaCreacion, s.UltimoUso, s.Id == actual.SesionId))];
    }

    public async Task CerrarPropiaAsync(Guid sesionId, CancellationToken ct)
    {
        var sesion = await repositorio.ObtenerAsync(sesionId, ct);
        if (sesion is null || sesion.UsuarioId != actual.ExigirId())
            throw new NoEncontradoException("La sesión no existe.");
        await RevocarAsync(sesion, "Cierre de sesión", ct);
    }

    private static string? Recortar(string? valor, int maximo)
    {
        var texto = valor?.Trim();
        return string.IsNullOrEmpty(texto) ? null : texto.Length <= maximo ? texto : texto[..maximo];
    }
}
