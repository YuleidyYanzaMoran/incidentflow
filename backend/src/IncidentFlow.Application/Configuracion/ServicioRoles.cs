using System.Globalization;
using System.Text;
using IncidentFlow.Application.Comun;
using IncidentFlow.Application.Seguridad;
using IncidentFlow.Application.Usuarios;
using IncidentFlow.Domain.Comun;
using IncidentFlow.Domain.Excepciones;
using IncidentFlow.Domain.Seguridad;

namespace IncidentFlow.Application.Configuracion;

public sealed record ModuloDto(
    Guid Id, string Codigo, string Nombre, string Icono, bool VisibleEnMenu, Guid? PadreId, int Posicion, bool Activo, string Ambito,
    PermisoDto AccionesAplicables)
{
    public static ModuloDto Desde(Modulo m) =>
        new(m.Id, m.Codigo, m.Nombre, m.Icono, m.VisibleEnMenu, m.PadreId, m.Posicion, m.Activo, m.Ambito.ACodigo(),
            PermisoDto.Desde(m.Codigo, m.AccionesAplicables));
}

public sealed record DatosModulo(string? Nombre, string? Icono, int Posicion, bool VisibleEnMenu, bool Activo);

public sealed record RolDto(
    Guid Id, string Codigo, string Nombre, int Nivel, bool EsAdministrativo, bool EsSistema, string AlcanceIncidencias)
{
    public static RolDto Desde(Rol r) =>
        new(r.Id, r.Codigo, r.Nombre, r.Nivel, r.EsAdministrativo, r.EsSistema, r.AlcanceIncidencias.ACodigo());
}

/// <summary><paramref name="EsAdministrativo"/> solo se tiene en cuenta al crear el rol.</summary>
public sealed record DatosRol(string? Nombre, int Nivel, bool EsAdministrativo, string? AlcanceIncidencias);

/// <summary>Módulos, roles y plantillas de permisos. Solo lo usa el superadministrador.</summary>
public sealed class ServicioRoles(
    IRepositorioRoles roles, IServicioPermisos permisos, IUnidadDeTrabajo unidad, IUsuarioActual actual, TimeProvider reloj)
{
    public async Task<IReadOnlyList<ModuloDto>> ModulosAsync(CancellationToken ct) =>
        [.. (await roles.ModulosAsync(ct)).Select(ModuloDto.Desde)];

    public async Task<ModuloDto> ActualizarModuloAsync(Guid id, DatosModulo datos, CancellationToken ct)
    {
        var modulo = (await roles.ModulosAsync(ct)).FirstOrDefault(m => m.Id == id)
            ?? throw new NoEncontradoException("El módulo no existe.");
        modulo.Actualizar(datos.Nombre, datos.Icono, datos.Posicion, datos.VisibleEnMenu, datos.Activo);
        await GuardarAsync(ct);
        return ModuloDto.Desde(modulo);
    }

    public async Task<IReadOnlyList<RolDto>> ListarAsync(CancellationToken ct) =>
        [.. (await roles.ListarAsync(ct)).Select(RolDto.Desde)];

    public async Task<RolDto> CrearAsync(DatosRol datos, CancellationToken ct)
    {
        var rol = new Rol(CrearCodigo(datos.Nombre), datos.Nombre, datos.Nivel, datos.EsAdministrativo, LeerAlcance(datos));
        if (await roles.PorCodigoAsync(rol.Codigo, ct) is not null)
            throw new ReglaNegocioException("Ya existe un rol con ese nombre.", "ROL_DUPLICADO");
        roles.Agregar(rol);
        await unidad.GuardarAsync(ct);
        return RolDto.Desde(rol);
    }

    public async Task<RolDto> ActualizarAsync(Guid id, DatosRol datos, CancellationToken ct)
    {
        var rol = await ExigirRolAsync(id, ct);
        rol.Actualizar(datos.Nombre, datos.Nivel, LeerAlcance(datos));
        await GuardarAsync(ct);
        return RolDto.Desde(rol);
    }

    public async Task EliminarAsync(Guid id, CancellationToken ct)
    {
        var rol = await ExigirRolAsync(id, ct);
        if (rol.EsSistema)
            throw new ReglaNegocioException("Los roles del sistema no se pueden eliminar.");
        if (await roles.TieneUsuariosAsync(id, ct))
            throw new ReglaNegocioException("El rol tiene usuarios asignados.", "ROL_EN_USO");

        var ahora = reloj.GetUtcNow().UtcDateTime;
        foreach (var permiso in rol.Permisos)
            permiso.MarcarEliminado(ahora, actual.UsuarioId);
        rol.MarcarEliminado(ahora, actual.UsuarioId);
        await GuardarAsync(ct);
    }

    public async Task<IReadOnlyList<PermisoDto>> PlantillaAsync(Guid id, CancellationToken ct) =>
        Describir(await ExigirRolAsync(id, ct), await roles.ModulosAsync(ct));

    /// <summary>Reemplaza la plantilla. Un módulo que no se envía queda sin permisos.</summary>
    public async Task<IReadOnlyList<PermisoDto>> CambiarPlantillaAsync(Guid id, IReadOnlyList<PermisoDto>? solicitados, CancellationToken ct)
    {
        var rol = await ExigirRolAsync(id, ct);
        if (rol.EsSuperAdmin)
            throw new ReglaNegocioException("La plantilla del superadministrador no se puede modificar.");

        var pedidos = ValidadorPermisos.PorModulo(solicitados);
        var modulos = await roles.ModulosAsync(ct);
        if (pedidos.Keys.Except(modulos.Select(m => m.Codigo)).FirstOrDefault() is { } desconocido)
            throw new ValidacionException($"El módulo '{desconocido}' no existe.");

        foreach (var modulo in modulos)
        {
            var acciones = pedidos.GetValueOrDefault(modulo.Codigo);
            rol.ValidarPermiso(modulo, acciones);
            var permiso = rol.Permisos.FirstOrDefault(p => p.ModuloId == modulo.Id);
            // La fila se conserva aunque quede sin acciones: así la carga inicial no la vuelve a crear.
            if (permiso is not null)
                permiso.Establecer(acciones);
            else if (acciones != Accion.Ninguna)
                roles.Agregar(new RolModulo(id, modulo.Id, acciones));
        }

        await GuardarAsync(ct);
        return Describir(rol, modulos);
    }

    private static IReadOnlyList<PermisoDto> Describir(Rol rol, List<Modulo> modulos) =>
        [.. modulos.Select(m => PermisoDto.Desde(
            m.Codigo, rol.Permisos.FirstOrDefault(p => p.ModuloId == m.Id)?.Acciones ?? Accion.Ninguna))];

    private async Task GuardarAsync(CancellationToken ct)
    {
        await unidad.GuardarAsync(ct);
        permisos.Invalidar();
    }

    private async Task<Rol> ExigirRolAsync(Guid id, CancellationToken ct) =>
        await roles.ObtenerAsync(id, ct) ?? throw new NoEncontradoException("El rol no existe.");

    private static AlcanceIncidencias LeerAlcance(DatosRol datos) =>
        CodigoEnum.TryParse<AlcanceIncidencias>(datos.AlcanceIncidencias, out var alcance)
            ? alcance
            : throw new ValidacionException("El alcance debe ser 'propias' o 'todas'.");

    /// <summary>"Técnico Nivel 2" → "tecnico_nivel_2".</summary>
    private static string CrearCodigo(string? nombre)
    {
        var codigo = new StringBuilder();
        foreach (var letra in (nombre ?? string.Empty).Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (char.IsAsciiLetterOrDigit(letra))
                codigo.Append(letra);
            else if (CharUnicodeInfo.GetUnicodeCategory(letra) != UnicodeCategory.NonSpacingMark && codigo.Length > 0 && codigo[^1] != '_')
                codigo.Append('_');
        }
        var resultado = codigo.ToString().Trim('_');
        return resultado.Length > 0 ? resultado : throw new ValidacionException("El nombre del rol debe tener letras o números.");
    }
}
