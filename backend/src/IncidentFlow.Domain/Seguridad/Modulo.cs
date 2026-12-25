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
/// backend para autorizar); el nombre, la posición y el estado se administran desde el panel.
/// </summary>
public class Modulo : EntidadEliminable
{
    private Modulo() { }

    public Modulo(string codigo, string nombre, int posicion, AmbitoModulo ambito, Accion accionesAplicables, Guid? padreId = null)
    {
        Codigo = codigo;
        Nombre = nombre;
        Posicion = posicion;
        Ambito = ambito;
        AccionesAplicables = accionesAplicables;
        PadreId = padreId;
    }

    public string Codigo { get; private set; } = null!;
    public string Nombre { get; private set; } = null!;
    public Guid? PadreId { get; private set; }
    public int Posicion { get; private set; }
    public bool Activo { get; private set; } = true;
    public AmbitoModulo Ambito { get; private set; }
    public Accion AccionesAplicables { get; private set; }

    public void Actualizar(string? nombre, int posicion, bool activo)
    {
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Trim().Length > 100)
            throw new ValidacionException("El nombre del módulo es obligatorio y admite hasta 100 caracteres.");
        if (posicion < 0)
            throw new ValidacionException("La posición del módulo no puede ser negativa.");
        if (!activo && Ambito == AmbitoModulo.Superadmin)
            throw new ReglaNegocioException("Los módulos de configuración no se pueden desactivar.");

        Nombre = nombre.Trim();
        Posicion = posicion;
        Activo = activo;
    }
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
