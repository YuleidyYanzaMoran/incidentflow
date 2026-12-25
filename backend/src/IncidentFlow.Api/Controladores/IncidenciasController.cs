using IncidentFlow.Api.Autorizacion;
using IncidentFlow.Application.Comun;
using IncidentFlow.Application.Incidencias;
using IncidentFlow.Domain.Comun;
using IncidentFlow.Domain.Excepciones;
using IncidentFlow.Domain.Incidencias;
using IncidentFlow.Domain.Seguridad;
using Microsoft.AspNetCore.Mvc;

namespace IncidentFlow.Api.Controladores;

[ApiController]
[Route("api/incidencias")]
public sealed class IncidenciasController(GestorIncidencias gestor) : ControllerBase
{
    [HttpGet, RequierePermiso(CodigosModulo.Incidencias, Accion.Lectura)]
    public Task<Pagina<IncidenciaDto>> Listar(
        [FromQuery] string? texto, [FromQuery] string? prioridad, [FromQuery] string? estado,
        [FromQuery(Name = "responsable_id")] Guid? responsableId, [FromQuery(Name = "sin_asignar")] bool sinAsignar,
        [FromQuery] string? orden, [FromQuery] int? pagina, [FromQuery] int? tamano, CancellationToken ct) =>
        gestor.ListarAsync(new FiltroIncidencias(
            texto, Leer<Prioridad>(prioridad, "prioridad"), Leer<EstadoIncidencia>(estado, "estado"), responsableId, sinAsignar,
            Leer<OrdenIncidencias>(orden, "orden") ?? OrdenIncidencias.Recientes, new Paginacion(pagina, tamano)), ct);

    [HttpGet("{id:guid}"), RequierePermiso(CodigosModulo.Incidencias, Accion.Lectura)]
    public Task<IncidenciaDto> Detalle(Guid id, CancellationToken ct) => gestor.DetalleAsync(id, ct);

    [HttpGet("{id:guid}/historial"), RequierePermiso(CodigosModulo.Incidencias, Accion.Lectura)]
    public Task<IReadOnlyList<HistorialDto>> Historial(Guid id, CancellationToken ct) => gestor.HistorialAsync(id, ct);

    [HttpGet("responsables"), RequierePermiso(CodigosModulo.IncidenciasAsignacion, Accion.Lectura)]
    public Task<IReadOnlyList<PersonaDto>> Responsables(CancellationToken ct) => gestor.ResponsablesAsync(ct);

    [HttpPost, RequierePermiso(CodigosModulo.Incidencias, Accion.Escritura)]
    public async Task<ActionResult<IncidenciaDto>> Registrar(DatosIncidencia datos, CancellationToken ct)
    {
        var incidencia = await gestor.RegistrarAsync(datos, ct);
        return CreatedAtAction(nameof(Detalle), new { id = incidencia.Id }, incidencia);
    }

    [HttpPut("{id:guid}"), RequierePermiso(CodigosModulo.Incidencias, Accion.Actualizacion)]
    public Task<IncidenciaDto> Actualizar(Guid id, DatosIncidencia datos, CancellationToken ct) => gestor.ActualizarAsync(id, datos, ct);

    [HttpPut("{id:guid}/asignacion"), RequierePermiso(CodigosModulo.IncidenciasAsignacion, Accion.Actualizacion)]
    public Task<IncidenciaDto> Asignar(Guid id, AsignacionIncidencia asignacion, CancellationToken ct) => gestor.AsignarAsync(id, asignacion, ct);

    [HttpPut("{id:guid}/estado"), RequierePermiso(CodigosModulo.IncidenciasEstados, Accion.Actualizacion)]
    public Task<IncidenciaDto> CambiarEstado(Guid id, CambioEstadoIncidencia cambio, CancellationToken ct) => gestor.CambiarEstadoAsync(id, cambio, ct);

    [HttpDelete("{id:guid}"), RequierePermiso(CodigosModulo.Incidencias, Accion.Eliminacion)]
    public async Task<IActionResult> Eliminar(Guid id, CancellationToken ct)
    {
        await gestor.EliminarAsync(id, ct);
        return NoContent();
    }

    private static T? Leer<T>(string? valor, string nombre) where T : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(valor))
            return null;
        return CodigoEnum.TryParse<T>(valor, out var leido)
            ? leido
            : throw new ValidacionException($"El filtro '{nombre}' no es válido.");
    }
}

[ApiController]
[Route("api/panel")]
public sealed class PanelController(GestorIncidencias gestor) : ControllerBase
{
    [HttpGet, RequierePermiso(CodigosModulo.Panel, Accion.Lectura)]
    public Task<PanelDto> Obtener(CancellationToken ct) => gestor.PanelAsync(ct);
}
