namespace IncidentFlow.Domain.Excepciones;

/// <summary>Error esperado: su mensaje es apto para mostrarse al usuario.</summary>
public abstract class ExcepcionDominio(string codigo, string mensaje) : Exception(mensaje)
{
    public string Codigo { get; } = codigo;
}

/// <summary>Un dato de entrada no es válido.</summary>
public sealed class ValidacionException(string mensaje, string codigo = "DATO_INVALIDO")
    : ExcepcionDominio(codigo, mensaje);

/// <summary>La operación contradice una regla de negocio o el estado actual del registro.</summary>
public sealed class ReglaNegocioException(string mensaje, string codigo = "REGLA_NEGOCIO")
    : ExcepcionDominio(codigo, mensaje);

public sealed class NoEncontradoException(string mensaje) : ExcepcionDominio("NO_ENCONTRADO", mensaje);

public sealed class AccesoDenegadoException(string mensaje, string codigo = "ACCESO_DENEGADO")
    : ExcepcionDominio(codigo, mensaje);

public sealed class NoAutenticadoException(string mensaje, string codigo = "NO_AUTENTICADO")
    : ExcepcionDominio(codigo, mensaje);

public sealed class AccesoBloqueadoException(TimeSpan restante, int nivel)
    : ExcepcionDominio("ACCESO_BLOQUEADO",
        $"Demasiados intentos fallidos. Intente de nuevo en {Math.Max(1, (int)Math.Ceiling(restante.TotalMinutes))} minuto(s).")
{
    public TimeSpan Restante { get; } = restante;
    public int Nivel { get; } = nivel;
}
