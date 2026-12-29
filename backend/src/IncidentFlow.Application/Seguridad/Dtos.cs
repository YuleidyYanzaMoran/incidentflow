using IncidentFlow.Domain.Seguridad;

namespace IncidentFlow.Application.Seguridad;

public sealed record SolicitudRegistro(string? Nombre, string? Correo);
public sealed record SolicitudLogin(string? Correo, string? Clave, string? DispositivoId, string? DispositivoNombre);
public sealed record SolicitudCambioClave(string? ClaveActual, string? ClaveNueva);
public sealed record SolicitudRecuperacion(string? Correo);
public sealed record ConfirmacionRecuperacion(Guid SolicitudId, string? Codigo, string? ClaveNueva);

public sealed record MensajeDto(string Mensaje);
public sealed record RecuperacionSolicitadaDto(Guid SolicitudId, string Mensaje);

public sealed record PermisoDto(string Modulo, bool Lectura, bool Escritura, bool Actualizacion, bool Eliminacion)
{
    public static PermisoDto Desde(string modulo, Accion acciones) => new(
        modulo,
        acciones.HasFlag(Accion.Lectura),
        acciones.HasFlag(Accion.Escritura),
        acciones.HasFlag(Accion.Actualizacion),
        acciones.HasFlag(Accion.Eliminacion));

    public Accion AAcciones() =>
        (Lectura ? Accion.Lectura : 0) | (Escritura ? Accion.Escritura : 0) |
        (Actualizacion ? Accion.Actualizacion : 0) | (Eliminacion ? Accion.Eliminacion : 0);
}

/// <summary>Opción del menú del usuario. <paramref name="Padre"/> es el código del módulo que la agrupa.</summary>
public sealed record ModuloPerfilDto(string Codigo, string Nombre, string Icono, string? Padre, int Posicion);

public sealed record PerfilDto(
    Guid Id, string Nombre, string Correo, string Rol, string RolNombre, bool EsAdministrativo, bool DebeCambiarClave,
    IReadOnlyList<PermisoDto> Permisos, IReadOnlyList<ModuloPerfilDto> Modulos);

public sealed record SesionDto(
    Guid Id, string? Dispositivo, string? Ip, string? AgenteUsuario, DateTime Inicio, DateTime UltimoUso, bool EsActual);

/// <summary>Tokens recién emitidos. Viajan en cookies, no en el cuerpo de la respuesta.</summary>
public sealed record TokensEmitidos(
    string TokenAcceso, DateTime TokenAccesoExpira, string TokenRefresco, DateTime TokenRefrescoExpira, PerfilDto Usuario);
