using IncidentFlow.Domain.Excepciones;

namespace IncidentFlow.Application.Comun;

/// <summary>Quién hace la petición actual. Fuera de una petición HTTP todo es null.</summary>
public interface IUsuarioActual
{
    Guid? UsuarioId { get; }
    Guid? SesionId { get; }
    string? Correo { get; }
    string? Ip { get; }
    string? AgenteUsuario { get; }
    Guid? TrazaId { get; }
}

public static class UsuarioActualExtensiones
{
    public static Guid ExigirId(this IUsuarioActual actual) =>
        actual.UsuarioId ?? throw new NoAutenticadoException("Debe iniciar sesión.");

    public static Guid ExigirSesion(this IUsuarioActual actual) =>
        actual.SesionId ?? throw new NoAutenticadoException("Debe iniciar sesión.");
}

public interface IUnidadDeTrabajo
{
    Task GuardarAsync(CancellationToken ct = default);

    /// <summary>Ejecuta la operación en una transacción; si lanza una excepción, revierte todo.</summary>
    Task EnTransaccionAsync(Func<Task> operacion, CancellationToken ct = default);
}

public sealed record Pagina<T>(IReadOnlyList<T> Elementos, int NumeroPagina, int Tamano, long Total);

public readonly record struct Paginacion
{
    public const int TamanoMaximo = 100;

    public Paginacion(int? numero, int? tamano)
    {
        // El tope evita un desplazamiento que desborde el entero.
        Numero = Math.Clamp(numero ?? 1, 1, 1_000_000);
        Tamano = Math.Clamp(tamano ?? 20, 1, TamanoMaximo);
    }

    public int Numero { get; }
    public int Tamano { get; }
    public int Desplazamiento => (Numero - 1) * Tamano;
}
