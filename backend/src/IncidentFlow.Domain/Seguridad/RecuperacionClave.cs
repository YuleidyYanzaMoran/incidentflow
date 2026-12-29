using IncidentFlow.Domain.Comun;

namespace IncidentFlow.Domain.Seguridad;

/// <summary>Solicitud de recuperación de clave con un código de un solo uso enviado por correo.</summary>
public class RecuperacionClave : Entidad
{
    private RecuperacionClave() { }

    public RecuperacionClave(Guid id, Guid usuarioId, string hashCodigo, DateTime ahora, DateTime expiraEn, string? ip, string? agenteUsuario)
    {
        Id = id;
        FechaCreacion = ahora;
        UsuarioId = usuarioId;
        HashCodigo = hashCodigo;
        ExpiraEn = expiraEn;
        Ip = ip;
        AgenteUsuario = agenteUsuario;
    }

    public Guid UsuarioId { get; private set; }
    public Usuario Usuario { get; private set; } = null!;
    public string HashCodigo { get; private set; } = null!;
    public DateTime ExpiraEn { get; private set; }
    public int Intentos { get; private set; }
    public DateTime? UsadaEn { get; private set; }
    public DateTime? AnuladaEn { get; private set; }
    public string? Ip { get; private set; }
    public string? AgenteUsuario { get; private set; }

    public void Anular(DateTime ahora) => AnuladaEn ??= ahora;
}

public enum TipoIntento
{
    /// <summary>Fallos de autenticación desde una IP.</summary>
    Ip,

    /// <summary>Fallos de autenticación contra un correo.</summary>
    Usuario,

    /// <summary>Solicitudes públicas (registro y recuperación) desde una IP.</summary>
    SolicitudIp,
}

/// <summary>Contador del bloqueo progresivo. Se actualiza con SQL atómico, no desde la entidad.</summary>
public class IntentoAcceso : Entidad
{
    private IntentoAcceso() { }

    public TipoIntento Tipo { get; private set; }
    public string Valor { get; private set; } = null!;
    public int Intentos { get; private set; }
    public int Nivel { get; private set; }
    public DateTime VentanaInicio { get; private set; }
    public DateTime UltimoFalloEn { get; private set; }
    public DateTime? BloqueadoHasta { get; private set; }
}
