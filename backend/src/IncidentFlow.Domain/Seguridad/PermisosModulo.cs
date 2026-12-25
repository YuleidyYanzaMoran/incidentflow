using IncidentFlow.Domain.Comun;

namespace IncidentFlow.Domain.Seguridad;

/// <summary>Casillas de permiso sobre un módulo.</summary>
public abstract class PermisosModulo : EntidadEliminable
{
    public Guid ModuloId { get; protected init; }
    public Modulo Modulo { get; private set; } = null!;

    public bool Lectura { get; private set; }
    public bool Escritura { get; private set; }
    public bool Actualizacion { get; private set; }
    public bool Eliminacion { get; private set; }

    public Accion Acciones =>
        (Lectura ? Accion.Lectura : 0) | (Escritura ? Accion.Escritura : 0) |
        (Actualizacion ? Accion.Actualizacion : 0) | (Eliminacion ? Accion.Eliminacion : 0);

    public void Establecer(Accion acciones)
    {
        Lectura = acciones.HasFlag(Accion.Lectura);
        Escritura = acciones.HasFlag(Accion.Escritura);
        Actualizacion = acciones.HasFlag(Accion.Actualizacion);
        Eliminacion = acciones.HasFlag(Accion.Eliminacion);
    }
}

/// <summary>Plantilla de permisos de un rol: aplica a todos sus usuarios.</summary>
public class RolModulo : PermisosModulo
{
    private RolModulo() { }

    public RolModulo(Guid rolId, Guid moduloId, Accion acciones)
    {
        RolId = rolId;
        ModuloId = moduloId;
        Establecer(acciones);
    }

    public Guid RolId { get; private init; }
}

/// <summary>Restricción de un usuario: solo puede quitar permisos a la plantilla de su rol, nunca agregar.</summary>
public class UsuarioModulo : PermisosModulo
{
    private UsuarioModulo() { }

    public UsuarioModulo(Guid usuarioId, Guid moduloId, Accion acciones)
    {
        UsuarioId = usuarioId;
        ModuloId = moduloId;
        Establecer(acciones);
    }

    public Guid UsuarioId { get; private init; }
}

public static class PermisoEfectivo
{
    /// <summary>Plantilla del rol Y restricción del usuario. Sin restricción, vale la plantilla.</summary>
    public static Accion Calcular(Accion plantilla, Accion? restriccion) =>
        restriccion is { } limite ? plantilla & limite : plantilla;
}
