using IncidentFlow.Api.Autorizacion;
using IncidentFlow.Application.Configuracion;
using IncidentFlow.Application.Seguridad;
using IncidentFlow.Domain.Seguridad;
using Microsoft.AspNetCore.Mvc;

namespace IncidentFlow.Api.Controladores;

/// <summary>Panel de configuración del superadministrador.</summary>
[ApiController]
[Route("api/configuracion")]
public sealed class ConfiguracionController(ServicioRoles roles, ServicioParametros parametros) : ControllerBase
{
    [HttpGet("modulos"), RequierePermiso(CodigosModulo.ConfiguracionModulos, Accion.Lectura)]
    public Task<IReadOnlyList<ModuloDto>> Modulos(CancellationToken ct) => roles.ModulosAsync(ct);

    [HttpPut("modulos/{id:guid}"), RequierePermiso(CodigosModulo.ConfiguracionModulos, Accion.Actualizacion)]
    public Task<ModuloDto> ActualizarModulo(Guid id, DatosModulo datos, CancellationToken ct) => roles.ActualizarModuloAsync(id, datos, ct);

    [HttpGet("roles"), RequierePermiso(CodigosModulo.ConfiguracionRoles, Accion.Lectura)]
    public Task<IReadOnlyList<RolDto>> Roles(CancellationToken ct) => roles.ListarAsync(ct);

    [HttpPost("roles"), RequierePermiso(CodigosModulo.ConfiguracionRoles, Accion.Escritura)]
    public async Task<ActionResult<RolDto>> CrearRol(DatosRol datos, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await roles.CrearAsync(datos, ct));

    [HttpPut("roles/{id:guid}"), RequierePermiso(CodigosModulo.ConfiguracionRoles, Accion.Actualizacion)]
    public Task<RolDto> ActualizarRol(Guid id, DatosRol datos, CancellationToken ct) => roles.ActualizarAsync(id, datos, ct);

    [HttpDelete("roles/{id:guid}"), RequierePermiso(CodigosModulo.ConfiguracionRoles, Accion.Eliminacion)]
    public async Task<IActionResult> EliminarRol(Guid id, CancellationToken ct)
    {
        await roles.EliminarAsync(id, ct);
        return NoContent();
    }

    [HttpGet("roles/{id:guid}/plantilla"), RequierePermiso(CodigosModulo.ConfiguracionRoles, Accion.Lectura)]
    public Task<IReadOnlyList<PermisoDto>> Plantilla(Guid id, CancellationToken ct) => roles.PlantillaAsync(id, ct);

    [HttpPut("roles/{id:guid}/plantilla"), RequierePermiso(CodigosModulo.ConfiguracionRoles, Accion.Actualizacion)]
    public Task<IReadOnlyList<PermisoDto>> CambiarPlantilla(Guid id, List<PermisoDto> permisos, CancellationToken ct) =>
        roles.CambiarPlantillaAsync(id, permisos, ct);

    [HttpGet("parametros"), RequierePermiso(CodigosModulo.ConfiguracionParametros, Accion.Lectura)]
    public Task<IReadOnlyList<ParametroDto>> Parametros(CancellationToken ct) => parametros.ListarAsync(ct);

    [HttpPut("parametros/{clave}"), RequierePermiso(CodigosModulo.ConfiguracionParametros, Accion.Actualizacion)]
    public Task<ParametroDto> CambiarParametro(string clave, CambioParametro cambio, CancellationToken ct) =>
        parametros.CambiarAsync(clave, cambio, ct);
}
