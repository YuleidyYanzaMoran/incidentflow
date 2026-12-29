using IncidentFlow.Domain.Comun;
using IncidentFlow.Domain.Excepciones;

namespace IncidentFlow.Domain.Seguridad;

/// <summary>Qué incidencias alcanza a ver y editar un rol.</summary>
public enum AlcanceIncidencias
{
    Propias,
    Todas,
}

public static class CodigosRol
{
    public const string SuperAdmin = "superadmin";
    public const string Administrador = "administrador";
    public const string Tecnico = "tecnico";
    public const string Usuario = "usuario";
}

public class Rol : EntidadEliminable
{
    private Rol() { }

    public Rol(string codigo, string? nombre, int nivel, bool esAdministrativo, AlcanceIncidencias alcance, bool esSistema = false)
    {
        Codigo = codigo;
        EsAdministrativo = esAdministrativo;
        EsSistema = esSistema;
        Establecer(nombre, nivel, alcance);
    }

    public string Codigo { get; private set; } = null!;
    public string Nombre { get; private set; } = null!;

    /// <summary>Posición en la jerarquía: 1 es la más alta. Un rol solo gestiona niveles inferiores al suyo.</summary>
    public int Nivel { get; private set; }

    public bool EsAdministrativo { get; private set; }

    /// <summary>Rol cargado por el sistema: no se puede eliminar ni cambiar de nivel.</summary>
    public bool EsSistema { get; private set; }

    public AlcanceIncidencias AlcanceIncidencias { get; private set; }

    public ICollection<RolModulo> Permisos { get; } = [];

    public bool EsSuperAdmin => Codigo == CodigosRol.SuperAdmin;

    /// <summary>Solo técnicos y administradores pueden ser responsables de una incidencia.</summary>
    public bool PuedeSerResponsable => Codigo is CodigosRol.Tecnico or CodigosRol.Administrador;

    public bool PuedeGestionar(Rol otro) =>
        EsSuperAdmin || (EsAdministrativo && otro.Nivel > Nivel);

    public void Actualizar(string? nombre, int nivel, AlcanceIncidencias alcance)
    {
        if (EsSuperAdmin)
            throw new ReglaNegocioException("El rol de superadministrador no se puede modificar.");
        if (EsSistema && nivel != Nivel)
            throw new ReglaNegocioException("No se puede cambiar el nivel de un rol del sistema.");
        Establecer(nombre, nivel, alcance);
    }

    /// <summary>Verifica que este rol pueda recibir esas acciones sobre el módulo.</summary>
    public void ValidarPermiso(Modulo modulo, Accion acciones)
    {
        if (acciones == Accion.Ninguna)
            return;
        if ((acciones & ~modulo.AccionesAplicables) != 0)
            throw new ValidacionException($"El módulo '{modulo.Nombre}' no admite todas las acciones indicadas.");
        if (modulo.Ambito == AmbitoModulo.Superadmin && !EsSuperAdmin)
            throw new ReglaNegocioException($"El módulo '{modulo.Nombre}' es exclusivo del superadministrador.");
        if (modulo.Ambito == AmbitoModulo.Administrativo && !EsAdministrativo)
            throw new ReglaNegocioException($"El módulo '{modulo.Nombre}' solo se puede asignar a roles administrativos.");
        if (modulo.Codigo == CodigosModulo.Incidencias && acciones.HasFlag(Accion.Eliminacion) && !EsAdministrativo)
            throw new ReglaNegocioException("Solo un rol administrativo puede eliminar incidencias.");
    }

    private void Establecer(string? nombre, int nivel, AlcanceIncidencias alcance)
    {
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Trim().Length > 50)
            throw new ValidacionException("El nombre del rol es obligatorio y admite hasta 50 caracteres.");
        if (nivel is < 1 or > 99 || (nivel == 1 && !EsSuperAdmin))
            throw new ValidacionException("El nivel del rol debe estar entre 2 y 99.");
        Nombre = nombre.Trim();
        Nivel = nivel;
        AlcanceIncidencias = alcance;
    }
}
