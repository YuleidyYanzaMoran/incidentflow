using IncidentFlow.Application.Comun;
using IncidentFlow.Application.Configuracion;
using IncidentFlow.Application.Seguridad;
using IncidentFlow.Domain.Excepciones;
using IncidentFlow.Domain.Seguridad;

namespace IncidentFlow.Application.Usuarios;

public sealed record FiltroUsuarios(string? Texto, Guid? RolId, bool? Activo, Paginacion Paginacion);

public interface IRepositorioUsuarios
{
    void Agregar(Usuario usuario);
    void Agregar(UsuarioModulo restriccion);

    /// <summary>Usuario con su rol y sus restricciones.</summary>
    Task<Usuario?> ObtenerAsync(Guid id, CancellationToken ct = default);
    Task<Usuario?> PorCorreoAsync(string correo, CancellationToken ct = default);
    Task<bool> ExisteCorreoAsync(string correo, Guid? excepto, CancellationToken ct = default);

    /// <summary>Usuarios de roles con nivel mayor al indicado.</summary>
    Task<Pagina<Usuario>> ListarAsync(FiltroUsuarios filtro, int nivelMinimo, CancellationToken ct = default);
    Task<int> OtrosSuperAdminsActivosAsync(Guid excepto, CancellationToken ct = default);
    Task<List<Usuario>> ResponsablesAsync(CancellationToken ct = default);
}

public sealed record UsuarioDto(
    Guid Id, string Nombre, string Correo, Guid RolId, string Rol, bool Activo, bool DebeCambiarClave, DateTime FechaCreacion)
{
    public static UsuarioDto Desde(Usuario u) =>
        new(u.Id, u.Nombre, u.Correo, u.RolId, u.Rol.Nombre, u.Activo, u.DebeCambiarClave, u.FechaCreacion);
}

public sealed record DatosUsuario(string? Nombre, string? Correo, Guid RolId);
public sealed record CambioActivo(bool Activo);

/// <summary>Un módulo con lo que permite la plantilla del rol y lo que conserva el usuario.</summary>
public sealed record PermisoUsuarioDto(string Modulo, string Nombre, PermisoDto Plantilla, PermisoDto Efectivo);

/// <summary>Administración de usuarios, según la jerarquía de roles.</summary>
public sealed class ServicioUsuarios(
    IRepositorioUsuarios usuarios,
    IRepositorioRoles roles,
    ServicioSesiones sesiones,
    IServicioPermisos permisos,
    IHasherClaves hasher,
    IGeneradorSecretos secretos,
    INotificadorCorreo correo,
    IParametrosSistema parametros,
    IUnidadDeTrabajo unidad,
    IUsuarioActual actual,
    TimeProvider reloj)
{
    public async Task<Pagina<UsuarioDto>> ListarAsync(FiltroUsuarios filtro, CancellationToken ct)
    {
        var gestor = await RolGestorAsync(ct);
        var pagina = await usuarios.ListarAsync(filtro, gestor.EsSuperAdmin ? 0 : gestor.Nivel, ct);
        return new([.. pagina.Elementos.Select(UsuarioDto.Desde)], pagina.NumeroPagina, pagina.Tamano, pagina.Total);
    }

    public async Task<UsuarioDto> ObtenerAsync(Guid id, CancellationToken ct) =>
        UsuarioDto.Desde(await GestionableAsync(id, ct));

    /// <summary>Roles que quien hace la petición puede asignar.</summary>
    public async Task<IReadOnlyList<RolAsignableDto>> RolesAsignablesAsync(CancellationToken ct)
    {
        var gestor = await RolGestorAsync(ct);
        return [.. (await roles.ListarAsync(ct)).Where(gestor.PuedeGestionar).Select(r => new RolAsignableDto(r.Id, r.Codigo, r.Nombre))];
    }

    public async Task<UsuarioDto> CrearAsync(DatosUsuario datos, CancellationToken ct)
    {
        var usuario = new Usuario(datos.Nombre, datos.Correo, await RolAsignableAsync(datos.RolId, ct));
        await ExigirCorreoLibreAsync(usuario.Correo, null, ct);

        var (clave, horas) = await AsignarClaveTemporalAsync(usuario, ct);
        usuarios.Agregar(usuario);
        await unidad.GuardarAsync(ct);
        correo.ClaveTemporal(usuario, clave, esRestablecimiento: false, horas);
        return UsuarioDto.Desde(usuario);
    }

    public async Task<UsuarioDto> ActualizarAsync(Guid id, DatosUsuario datos, CancellationToken ct)
    {
        var usuario = await GestionableAsync(id, ct);
        usuario.ActualizarDatos(datos.Nombre, datos.Correo);
        await ExigirCorreoLibreAsync(usuario.Correo, id, ct);

        if (datos.RolId == usuario.RolId)
        {
            await unidad.GuardarAsync(ct);
            return UsuarioDto.Desde(usuario);
        }

        ExigirOtroUsuario(id, "No puede cambiar su propio rol.");
        var rol = await RolAsignableAsync(datos.RolId, ct);
        await ExigirOtroSuperAdminAsync(usuario, ct);
        usuario.CambiarRol(rol);

        // Las restricciones se definieron sobre la plantilla del rol anterior.
        var ahora = reloj.GetUtcNow().UtcDateTime;
        foreach (var restriccion in usuario.Restricciones)
            restriccion.MarcarEliminado(ahora, actual.UsuarioId);

        await sesiones.RevocarTodasAsync(id, "Cambio de rol", null, ct);
        permisos.Invalidar();
        return UsuarioDto.Desde(usuario);
    }

    public async Task<UsuarioDto> EstablecerActivoAsync(Guid id, bool activo, CancellationToken ct)
    {
        ExigirOtroUsuario(id, "No puede activar ni desactivar su propio usuario.");
        var usuario = await GestionableAsync(id, ct);
        if (activo)
        {
            usuario.EstablecerActivo(true);
            await unidad.GuardarAsync(ct);
        }
        else
        {
            await ExigirOtroSuperAdminAsync(usuario, ct);
            usuario.EstablecerActivo(false);
            await sesiones.RevocarTodasAsync(id, "Usuario desactivado", null, ct);
        }
        permisos.Invalidar();
        return UsuarioDto.Desde(usuario);
    }

    public async Task EliminarAsync(Guid id, CancellationToken ct)
    {
        ExigirOtroUsuario(id, "No puede eliminar su propio usuario.");
        var usuario = await GestionableAsync(id, ct);
        await ExigirOtroSuperAdminAsync(usuario, ct);
        usuario.MarcarEliminado(reloj.GetUtcNow().UtcDateTime, actual.UsuarioId);
        await sesiones.RevocarTodasAsync(id, "Usuario eliminado", null, ct);
        permisos.Invalidar();
    }

    /// <summary>Genera otra clave temporal. Solo viaja por correo: nunca se devuelve en la respuesta.</summary>
    public async Task RestablecerClaveAsync(Guid id, CancellationToken ct)
    {
        ExigirOtroUsuario(id, "Para cambiar su propia contraseña use la opción de cambio de contraseña.");
        var usuario = await GestionableAsync(id, ct);
        var (clave, horas) = await AsignarClaveTemporalAsync(usuario, ct);
        await sesiones.RevocarTodasAsync(id, "Contraseña restablecida", null, ct);
        permisos.Invalidar();
        correo.ClaveTemporal(usuario, clave, esRestablecimiento: true, horas);
    }

    public async Task<IReadOnlyList<PermisoUsuarioDto>> PermisosAsync(Guid id, CancellationToken ct)
    {
        var usuario = await GestionableAsync(id, ct);
        var rol = await roles.ObtenerAsync(usuario.RolId, ct) ?? throw new NoEncontradoException("El rol no existe.");
        return DescribirPermisos(usuario, rol);
    }

    /// <summary>Restringe al usuario. Un módulo que no se envía conserva la plantilla de su rol.</summary>
    public async Task<IReadOnlyList<PermisoUsuarioDto>> RestringirAsync(Guid id, IReadOnlyList<PermisoDto>? solicitados, CancellationToken ct)
    {
        ExigirOtroUsuario(id, "No puede cambiar sus propios permisos.");
        var usuario = await GestionableAsync(id, ct);
        if (usuario.Rol.EsSuperAdmin)
            throw new ReglaNegocioException("Los permisos del superadministrador no se pueden restringir.");
        var rol = await roles.ObtenerAsync(usuario.RolId, ct) ?? throw new NoEncontradoException("El rol no existe.");

        var pedidos = ValidadorPermisos.PorModulo(solicitados);
        var plantilla = rol.Permisos.ToDictionary(p => p.Modulo.Codigo);
        foreach (var (codigo, acciones) in pedidos)
        {
            if (!plantilla.TryGetValue(codigo, out var permitido) || (acciones & ~permitido.Acciones) != 0)
                throw new ReglaNegocioException($"El permiso sobre '{codigo}' excede la plantilla del rol.", "PERMISO_EXCEDE_PLANTILLA");
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        foreach (var permiso in rol.Permisos)
        {
            var actualRestriccion = usuario.Restricciones.FirstOrDefault(r => r.ModuloId == permiso.ModuloId);
            var restringe = pedidos.TryGetValue(permiso.Modulo.Codigo, out var acciones) && acciones != permiso.Acciones;
            if (!restringe)
                actualRestriccion?.MarcarEliminado(ahora, actual.UsuarioId);
            else if (actualRestriccion is not null)
                actualRestriccion.Establecer(acciones);
            else
                usuarios.Agregar(new UsuarioModulo(id, permiso.ModuloId, acciones));
        }

        await unidad.GuardarAsync(ct);
        permisos.Invalidar();
        return DescribirPermisos(usuario, rol);
    }

    private static IReadOnlyList<PermisoUsuarioDto> DescribirPermisos(Usuario usuario, Rol rol) =>
        [.. rol.Permisos.OrderBy(p => p.Modulo.Posicion).Select(p =>
        {
            var restriccion = usuario.Restricciones.FirstOrDefault(r => r.ModuloId == p.ModuloId && !r.EstaEliminado);
            return new PermisoUsuarioDto(
                p.Modulo.Codigo,
                p.Modulo.Nombre,
                PermisoDto.Desde(p.Modulo.Codigo, p.Acciones),
                PermisoDto.Desde(p.Modulo.Codigo, PermisoEfectivo.Calcular(p.Acciones, restriccion?.Acciones)));
        })];

    private async Task<Rol> RolGestorAsync(CancellationToken ct) =>
        (await permisos.ObtenerAsync(actual.ExigirId(), ct))?.Rol ?? throw new NoAutenticadoException("Debe iniciar sesión.");

    /// <summary>Un usuario fuera del alcance de quien pregunta se comporta como si no existiera.</summary>
    private async Task<Usuario> GestionableAsync(Guid id, CancellationToken ct)
    {
        var usuario = await usuarios.ObtenerAsync(id, ct);
        return usuario is not null && (await RolGestorAsync(ct)).PuedeGestionar(usuario.Rol)
            ? usuario
            : throw new NoEncontradoException("El usuario no existe.");
    }

    private async Task<Rol> RolAsignableAsync(Guid rolId, CancellationToken ct)
    {
        var rol = await roles.ObtenerAsync(rolId, ct) ?? throw new ValidacionException("El rol indicado no existe.");
        return (await RolGestorAsync(ct)).PuedeGestionar(rol)
            ? rol
            : throw new AccesoDenegadoException("No puede asignar ese rol.");
    }

    private async Task ExigirCorreoLibreAsync(string direccion, Guid? excepto, CancellationToken ct)
    {
        if (await usuarios.ExisteCorreoAsync(direccion, excepto, ct))
            throw new ReglaNegocioException("Ya existe un usuario con ese correo.", "CORREO_DUPLICADO");
    }

    private void ExigirOtroUsuario(Guid id, string mensaje)
    {
        if (id == actual.ExigirId())
            throw new ReglaNegocioException(mensaje);
    }

    private async Task ExigirOtroSuperAdminAsync(Usuario usuario, CancellationToken ct)
    {
        if (usuario.Rol.EsSuperAdmin && await usuarios.OtrosSuperAdminsActivosAsync(usuario.Id, ct) == 0)
            throw new ReglaNegocioException("Debe quedar al menos un superadministrador activo.", "ULTIMO_SUPERADMIN");
    }

    private async Task<(string Clave, int Horas)> AsignarClaveTemporalAsync(Usuario usuario, CancellationToken ct)
    {
        var horas = (await parametros.ObtenerAsync(ct)).ClaveTemporalHoras;
        var clave = secretos.ClaveTemporal();
        usuario.AsignarClaveTemporal(hasher.Hash(clave), reloj.GetUtcNow().UtcDateTime.AddHours(horas));
        return (clave, horas);
    }
}

public sealed record RolAsignableDto(Guid Id, string Codigo, string Nombre);

public static class ValidadorPermisos
{
    /// <summary>Agrupa los permisos por código de módulo y rechaza módulos vacíos o repetidos.</summary>
    public static Dictionary<string, Accion> PorModulo(IReadOnlyList<PermisoDto>? permisos)
    {
        var resultado = new Dictionary<string, Accion>();
        foreach (var permiso in permisos ?? throw new ValidacionException("Debe indicar la lista de permisos."))
        {
            if (string.IsNullOrWhiteSpace(permiso?.Modulo) || !resultado.TryAdd(permiso.Modulo, permiso.AAcciones()))
                throw new ValidacionException("La lista de permisos tiene módulos vacíos o repetidos.");
        }
        return resultado;
    }
}
