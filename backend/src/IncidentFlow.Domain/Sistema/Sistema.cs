using IncidentFlow.Domain.Comun;

namespace IncidentFlow.Domain.Sistema;

public enum EstadoCorreo
{
    Enviado,
    Fallido,
}

/// <summary>Resultado de un envío. Nunca guarda el contenido, porque puede llevar una clave o un código.</summary>
public class CorreoEnviado : Entidad
{
    private CorreoEnviado() { }

    public CorreoEnviado(Guid? usuarioId, string destinatario, string tipo, EstadoCorreo estado, string? error)
    {
        UsuarioId = usuarioId;
        Destinatario = destinatario;
        Tipo = tipo;
        Estado = estado;
        Error = error;
    }

    public Guid? UsuarioId { get; private set; }
    public string Destinatario { get; private set; } = null!;
    public string Tipo { get; private set; } = null!;
    public EstadoCorreo Estado { get; private set; }
    public string? Error { get; private set; }
}

/// <summary>
/// Cambio a la espera de copiarse a la base de auditoría. Se guarda en la misma transacción que el
/// cambio de negocio, así que nunca se pierde aunque la otra base no esté disponible.
/// </summary>
public class AuditoriaPendiente : Entidad
{
    private AuditoriaPendiente() { }

    public AuditoriaPendiente(Guid? trazaId, string contenido)
    {
        TrazaId = trazaId;
        Contenido = contenido;
    }

    public Guid? TrazaId { get; private set; }
    public string Contenido { get; private set; } = null!;
    public DateTime? ProcesadoEn { get; private set; }
    public int Intentos { get; private set; }
    public string? UltimoError { get; private set; }
}
