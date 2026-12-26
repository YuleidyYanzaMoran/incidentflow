using IncidentFlow.Domain.Seguridad;

namespace IncidentFlow.Application.Seguridad;

public interface IHasherClaves
{
    string Hash(string clave);
    bool Verificar(string clave, string hashGuardado);

    /// <summary>Gasta el mismo tiempo que una verificación real, para no revelar qué correos existen.</summary>
    void SimularVerificacion(string clave);
}

public interface IGeneradorSecretos
{
    string ClaveTemporal();
    string CodigoRecuperacion();
    string HashCodigo(Guid solicitudId, string codigo);
    bool CodigoCorrecto(Guid solicitudId, string? codigo, string hashGuardado);
    string TokenRefresco();
    string HashToken(string token);
}

public interface IEmisorTokenAcceso
{
    string Emitir(Usuario usuario, Guid sesionId, DateTime expira);
}

/// <summary>Correos del sistema. Encola y vuelve de inmediato; el envío ocurre en segundo plano.</summary>
public interface INotificadorCorreo
{
    void ClaveTemporal(Usuario usuario, string clave, bool esRestablecimiento, int horasVigencia);
    void CodigoRecuperacion(Usuario usuario, string codigo, int minutosVigencia);
    void ClaveCambiada(Usuario usuario);
}

/// <summary>Bloqueo progresivo por IP y por correo.</summary>
public interface ILimitadorAcceso
{
    /// <summary>Lanza <see cref="Domain.Excepciones.AccesoBloqueadoException"/> si hay un bloqueo vigente.</summary>
    Task ExigirSinBloqueoAsync(string? correo, CancellationToken ct = default);
    Task RegistrarFalloAsync(string? correo, CancellationToken ct = default);
    Task RegistrarExitoAsync(string correo, CancellationToken ct = default);

    /// <summary>Cuenta una solicitud pública de esta IP. Devuelve false si agotó su cupo por hora.</summary>
    Task<bool> RegistrarSolicitudAsync(CancellationToken ct = default);
}

/// <summary>Deja constancia de accesos y consultas sensibles en la base de auditoría.</summary>
public interface IRegistroEventos
{
    void Acceso(string mensaje, bool exitoso, Guid? usuarioId = null, string? correo = null);
    void Consulta(string mensaje);
}

/// <summary>Permisos vigentes de un usuario, ya combinados con sus restricciones.</summary>
public sealed record PermisosUsuario(
    Guid UsuarioId,
    Rol Rol,
    bool DebeCambiarClave,
    IReadOnlyDictionary<string, Accion> Modulos,
    IReadOnlyList<ModuloPerfilDto> Menu)
{
    public bool Tiene(string modulo, Accion accion) =>
        Modulos.TryGetValue(modulo, out var acciones) && acciones.HasFlag(accion);
}

public interface IServicioPermisos
{
    /// <summary>Permisos del usuario, o null si no existe, está inactivo o fue eliminado.</summary>
    Task<PermisosUsuario?> ObtenerAsync(Guid usuarioId, CancellationToken ct = default);

    /// <summary>Se llama después de guardar cualquier cambio en usuarios, roles, módulos o permisos.</summary>
    void Invalidar();
}

public interface IValidadorSesiones
{
    Task<bool> EstaActivaAsync(Guid sesionId, Guid usuarioId, CancellationToken ct = default);
    void Invalidar(Guid sesionId);
}

public interface IRepositorioSesiones
{
    void Agregar(Sesion sesion);
    void Agregar(TokenRefresco token);
    Task<List<Sesion>> ActivasAsync(Guid usuarioId, DateTime ahora, CancellationToken ct = default);
    Task<Sesion?> ObtenerAsync(Guid id, CancellationToken ct = default);

    /// <summary>Token con su sesión, usuario y rol, aunque el usuario esté eliminado.</summary>
    Task<TokenRefresco?> BuscarTokenAsync(string hash, CancellationToken ct = default);

    /// <summary>Marca el token como usado. Devuelve false si otra petición lo usó antes.</summary>
    Task<bool> MarcarUsadoAsync(Guid tokenId, Guid reemplazadoPorId, DateTime ahora, CancellationToken ct = default);
}

public interface IRepositorioRecuperaciones
{
    void Agregar(RecuperacionClave recuperacion);
    Task<RecuperacionClave?> ObtenerAsync(Guid id, CancellationToken ct = default);
    Task<List<RecuperacionClave>> RecientesAsync(Guid usuarioId, DateTime desde, CancellationToken ct = default);

    /// <summary>Consume un intento de forma atómica. Devuelve false si no queda ninguno o ya no está vigente.</summary>
    Task<bool> ConsumirIntentoAsync(Guid id, int maximo, DateTime ahora, CancellationToken ct = default);

    /// <summary>Marca la solicitud como usada. Devuelve false si ya se había usado.</summary>
    Task<bool> MarcarUsadaAsync(Guid id, DateTime ahora, CancellationToken ct = default);
}

public interface IRepositorioRoles
{
    void Agregar(Rol rol);
    void Agregar(RolModulo permiso);
    Task<List<Rol>> ListarAsync(CancellationToken ct = default);

    /// <summary>Rol con su plantilla y los módulos de cada permiso.</summary>
    Task<Rol?> ObtenerAsync(Guid id, CancellationToken ct = default);
    Task<Rol?> PorCodigoAsync(string codigo, CancellationToken ct = default);
    Task<bool> TieneUsuariosAsync(Guid rolId, CancellationToken ct = default);
    Task<List<Modulo>> ModulosAsync(CancellationToken ct = default);
}
