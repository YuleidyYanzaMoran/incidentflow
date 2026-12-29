using IncidentFlow.Domain.Comun;
using IncidentFlow.Domain.Excepciones;

namespace IncidentFlow.Domain.Seguridad;

/// <summary>A qué roles puede asignarse un módulo.</summary>
public enum AmbitoModulo
{
    General,
    Administrativo,
    Superadmin,
}

/// <summary>
/// Área funcional sobre la que se otorgan permisos. El <see cref="Codigo"/> es fijo (lo usa el
/// backend para autorizar); el nombre, el icono, la posición, la visibilidad y el estado se administran desde el panel.
/// </summary>
public class Modulo : EntidadEliminable
{
    private Modulo() { }

    public Modulo(
        string codigo, string nombre, string icono, bool visibleEnMenu, int posicion, AmbitoModulo ambito, Accion accionesAplicables,
        Guid? padreId = null)
    {
        Codigo = codigo;
        Nombre = nombre;
        Icono = icono;
        VisibleEnMenu = visibleEnMenu;
        Posicion = posicion;
        Ambito = ambito;
        AccionesAplicables = accionesAplicables;
        PadreId = padreId;
    }

    public string Codigo { get; private set; } = null!;
    public string Nombre { get; private set; } = null!;

    /// <summary>Uno de <see cref="IconosModulo"/>; el frontend sabe dibujarlo.</summary>
    public string Icono { get; private set; } = null!;

    /// <summary>Hay módulos que solo sirven para dar permisos y no tienen pantalla propia.</summary>
    public bool VisibleEnMenu { get; private set; }

    public Guid? PadreId { get; private set; }
    public int Posicion { get; private set; }
    public bool Activo { get; private set; } = true;
    public AmbitoModulo Ambito { get; private set; }
    public Accion AccionesAplicables { get; private set; }

    public void Actualizar(string? nombre, string? icono, int posicion, bool visibleEnMenu, bool activo)
    {
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Trim().Length > 100)
            throw new ValidacionException("El nombre del módulo es obligatorio y admite hasta 100 caracteres.");
        if (icono is null || !IconosModulo.Todos.Contains(icono))
            throw new ValidacionException("El icono no está entre los disponibles.");
        if (posicion < 0)
            throw new ValidacionException("La posición del módulo no puede ser negativa.");
        if (!activo && Ambito == AmbitoModulo.Superadmin)
            throw new ReglaNegocioException("Los módulos de configuración no se pueden desactivar.");
        if (!visibleEnMenu && Ambito == AmbitoModulo.Superadmin)
            throw new ReglaNegocioException("Los módulos de configuración no se pueden ocultar del menú.");

        Nombre = nombre.Trim();
        Icono = icono;
        Posicion = posicion;
        VisibleEnMenu = visibleEnMenu;
        Activo = activo;
    }
}

/// <summary>Iconos que se pueden elegir. El frontend los dibuja en <c>navegacion.ts</c>: deben coincidir.</summary>
public static class IconosModulo
{
    public static readonly IReadOnlySet<string> Todos = new HashSet<string>
    {
        "incidencia", "grafico", "usuarios", "responsable", "registro", "ajustes", "modulos", "escudo",
        "controles", "estados", "carpeta", "campana", "herramienta", "reloj", "etiqueta", "monitor",
    };
}

/// <summary>Códigos de los módulos que el backend conoce.</summary>
public static class CodigosModulo
{
    public const string Incidencias = "incidencias";
    public const string IncidenciasAsignacion = "incidencias.asignacion";
    public const string IncidenciasEstados = "incidencias.estados";
    public const string Panel = "panel";
    public const string Usuarios = "usuarios";
    public const string Auditoria = "auditoria";
    public const string Configuracion = "configuracion";
    public const string ConfiguracionModulos = "configuracion.modulos";
    public const string ConfiguracionRoles = "configuracion.roles";
    public const string ConfiguracionParametros = "configuracion.parametros";
}
