using IncidentFlow.Domain.Comun;

namespace IncidentFlow.Domain.Seguridad;

/// <summary>Un dispositivo conectado. Revocarla invalida todos sus tokens.</summary>
public class Sesion : Entidad
{
    private Sesion() { }

    public Sesion(Guid usuarioId, string? dispositivoId, string? dispositivoNombre, string? ip, string? agenteUsuario, DateTime ahora, DateTime expiraEn)
    {
        UsuarioId = usuarioId;
        DispositivoId = dispositivoId;
        DispositivoNombre = dispositivoNombre;
        Ip = ip;
        AgenteUsuario = agenteUsuario;
        UltimoUso = ahora;
        ExpiraEn = expiraEn;
    }

    public Guid UsuarioId { get; private set; }
    public Usuario Usuario { get; private set; } = null!;
    public string? DispositivoId { get; private set; }
    public string? DispositivoNombre { get; private set; }
    public string? Ip { get; private set; }
    public string? AgenteUsuario { get; private set; }
    public DateTime UltimoUso { get; private set; }
    public DateTime ExpiraEn { get; private set; }
    public DateTime? RevocadaEn { get; private set; }
    public string? MotivoRevocacion { get; private set; }

    public bool EstaActiva(DateTime ahora) => RevocadaEn is null && ExpiraEn > ahora;

    public void RegistrarUso(DateTime ahora, DateTime expiraEn, string? ip)
    {
        UltimoUso = ahora;
        ExpiraEn = expiraEn;
        Ip = ip ?? Ip;
    }

    public void Revocar(DateTime ahora, string motivo)
    {
        if (RevocadaEn is not null)
            return;
        RevocadaEn = ahora;
        MotivoRevocacion = motivo;
    }
}

/// <summary>Token de refresco de un solo uso. Solo se guarda su hash.</summary>
public class TokenRefresco : Entidad
{
    private TokenRefresco() { }

    public TokenRefresco(Guid sesionId, string hashToken, DateTime expiraEn)
    {
        SesionId = sesionId;
        HashToken = hashToken;
        ExpiraEn = expiraEn;
    }

    public Guid SesionId { get; private set; }
    public Sesion Sesion { get; private set; } = null!;
    public string HashToken { get; private set; } = null!;
    public DateTime ExpiraEn { get; private set; }
    public DateTime? UsadoEn { get; private set; }
    public Guid? ReemplazadoPorId { get; private set; }
}
