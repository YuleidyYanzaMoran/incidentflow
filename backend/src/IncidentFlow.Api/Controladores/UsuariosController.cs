using IncidentFlow.Api.Autorizacion;
using IncidentFlow.Application.Comun;
using IncidentFlow.Application.Seguridad;
using IncidentFlow.Application.Usuarios;
using IncidentFlow.Domain.Seguridad;
using Microsoft.AspNetCore.Mvc;

namespace IncidentFlow.Api.Controladores;

[ApiController]
[Route("api/usuarios")]
public sealed class UsuariosController(ServicioUsuarios usuarios) : ControllerBase
{
    [HttpGet, RequierePermiso(CodigosModulo.Usuarios, Accion.Lectura)]
    public Task<Pagina<UsuarioDto>> Listar(
        [FromQuery] string? texto, [FromQuery(Name = "rol_id")] Guid? rolId, [FromQuery] bool? activo,
        [FromQuery] int? pagina, [FromQuery] int? tamano, CancellationToken ct) =>
        usuarios.ListarAsync(new FiltroUsuarios(texto, rolId, activo, new Paginacion(pagina, tamano)), ct);

    [HttpGet("roles"), RequierePermiso(CodigosModulo.Usuarios, Accion.Lectura)]
    public Task<IReadOnlyList<RolAsignableDto>> RolesAsignables(CancellationToken ct) => usuarios.RolesAsignablesAsync(ct);

    [HttpGet("{id:guid}"), RequierePermiso(CodigosModulo.Usuarios, Accion.Lectura)]
    public Task<UsuarioDto> Obtener(Guid id, CancellationToken ct) => usuarios.ObtenerAsync(id, ct);

    [HttpPost, RequierePermiso(CodigosModulo.Usuarios, Accion.Escritura)]
    public async Task<ActionResult<UsuarioDto>> Crear(DatosUsuario datos, CancellationToken ct)
    {
        var usuario = await usuarios.CrearAsync(datos, ct);
        return CreatedAtAction(nameof(Obtener), new { id = usuario.Id }, usuario);
    }

    [HttpPut("{id:guid}"), RequierePermiso(CodigosModulo.Usuarios, Accion.Actualizacion)]
    public Task<UsuarioDto> Actualizar(Guid id, DatosUsuario datos, CancellationToken ct) => usuarios.ActualizarAsync(id, datos, ct);

    [HttpPut("{id:guid}/activo"), RequierePermiso(CodigosModulo.Usuarios, Accion.Actualizacion)]
    public Task<UsuarioDto> EstablecerActivo(Guid id, CambioActivo cambio, CancellationToken ct) =>
        usuarios.EstablecerActivoAsync(id, cambio.Activo, ct);

    [HttpDelete("{id:guid}"), RequierePermiso(CodigosModulo.Usuarios, Accion.Eliminacion)]
    public async Task<IActionResult> Eliminar(Guid id, CancellationToken ct)
    {
        await usuarios.EliminarAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/restablecer-clave"), RequierePermiso(CodigosModulo.Usuarios, Accion.Actualizacion)]
    public async Task<IActionResult> RestablecerClave(Guid id, CancellationToken ct)
    {
        await usuarios.RestablecerClaveAsync(id, ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/permisos"), RequierePermiso(CodigosModulo.Usuarios, Accion.Lectura)]
    public Task<IReadOnlyList<PermisoUsuarioDto>> Permisos(Guid id, CancellationToken ct) => usuarios.PermisosAsync(id, ct);

    /// <summary>Restringe los permisos de un usuario. Nunca otorga más que la plantilla de su rol.</summary>
    [HttpPut("{id:guid}/permisos"), RequierePermiso(CodigosModulo.Usuarios, Accion.Actualizacion)]
    public Task<IReadOnlyList<PermisoUsuarioDto>> Restringir(Guid id, List<PermisoDto> permisos, CancellationToken ct) =>
        usuarios.RestringirAsync(id, permisos, ct);
}
