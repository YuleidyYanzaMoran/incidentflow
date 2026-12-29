using IncidentFlow.Application.Comun;
using IncidentFlow.Domain.Comun;
using IncidentFlow.Domain.Configuracion;
using IncidentFlow.Domain.Excepciones;

namespace IncidentFlow.Application.Configuracion;

/// <summary>Valores vigentes de los parámetros del sistema.</summary>
public sealed record ParametrosSistema(
    int FallosPorUsuario,
    int FallosPorIp,
    int[] SuspensionMinutos,
    int ReinicioNivelDias,
    int SolicitudesPorIpHora,
    TimeSpan TokenAcceso,
    TimeSpan DuracionSesion,
    int SesionesPorUsuario,
    int ClaveTemporalHoras,
    int CodigoMinutos,
    int CodigoIntentos);

public interface IParametrosSistema
{
    Task<ParametrosSistema> ObtenerAsync(CancellationToken ct = default);
    void Invalidar();
}

public interface IRepositorioParametros
{
    Task<List<Parametro>> ListarAsync(CancellationToken ct = default);
    Task<Parametro?> ObtenerAsync(string clave, CancellationToken ct = default);
}

public sealed record ParametroDto(
    string Clave, string Valor, string Tipo, int Minimo, int Maximo, string Descripcion, DateTime? FechaActualizacion)
{
    public static ParametroDto Desde(Parametro p) =>
        new(p.Clave, p.Valor, p.Tipo.ACodigo(), p.Minimo, p.Maximo, p.Descripcion, p.FechaActualizacion);
}

public sealed record CambioParametro(string? Valor);

public sealed class ServicioParametros(
    IRepositorioParametros repositorio, IParametrosSistema parametros, IUnidadDeTrabajo unidad, IUsuarioActual actual)
{
    public async Task<IReadOnlyList<ParametroDto>> ListarAsync(CancellationToken ct) =>
        [.. (await repositorio.ListarAsync(ct)).Select(ParametroDto.Desde)];

    public async Task<ParametroDto> CambiarAsync(string clave, CambioParametro cambio, CancellationToken ct)
    {
        var parametro = await repositorio.ObtenerAsync(clave, ct)
            ?? throw new NoEncontradoException("El parámetro no existe.");
        parametro.CambiarValor(cambio.Valor, actual.ExigirId());
        await unidad.GuardarAsync(ct);
        parametros.Invalidar();
        return ParametroDto.Desde(parametro);
    }
}
