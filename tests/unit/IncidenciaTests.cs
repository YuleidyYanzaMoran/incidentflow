using IncidentFlow.Domain.Excepciones;
using IncidentFlow.Domain.Incidencias;
using IncidentFlow.Domain.Seguridad;
using Xunit;

namespace IncidentFlow.Unit.Tests;

public class IncidenciaTests
{
    private static readonly DateTime Ahora = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);
    private static Incidencia Nueva() => new("Fallo de red", "Sin conexión", Prioridad.Media, Guid.NewGuid(), Ahora);

    [Fact]
    public void TituloObligatorio() =>
        Assert.Equal("TITULO_OBLIGATORIO", Assert.Throws<ValidacionException>(() =>
            new Incidencia("  ", "", Prioridad.Baja, Guid.NewGuid(), Ahora)).Codigo);

    [Fact]
    public void PrioridadFueraDelCatalogo() =>
        Assert.Equal("PRIORIDAD_INVALIDA", Assert.Throws<ValidacionException>(() =>
            new Incidencia("Fallo", "", (Prioridad)99, Guid.NewGuid(), Ahora)).Codigo);

    [Fact]
    public void PrioridadesValidas()
    {
        foreach (var prioridad in Enum.GetValues<Prioridad>())
            Assert.Equal(prioridad, new Incidencia("Fallo", "", prioridad, Guid.NewGuid(), Ahora).Prioridad);
    }

    [Fact]
    public void ActualizarRegistraCambios()
    {
        var incidencia = Nueva();
        var cambios = incidencia.ActualizarDatos("Nuevo título", "Nueva descripción", Prioridad.Alta);
        Assert.Equal(3, cambios.Count);
        Assert.Equal("Nuevo título", incidencia.Titulo);
    }

    [Fact]
    public void CerradaNoAdmiteEdicion()
    {
        var incidencia = Nueva();
        incidencia.CambiarEstado(EstadoIncidencia.EnProceso, null, Ahora);
        incidencia.CambiarEstado(EstadoIncidencia.Resuelta, Ahora, Ahora);
        incidencia.CambiarEstado(EstadoIncidencia.Cerrada, null, Ahora);
        Assert.Equal("INCIDENCIA_CERRADA", Assert.Throws<ReglaNegocioException>(() =>
            incidencia.ActualizarDatos("Cambio", "", Prioridad.Baja)).Codigo);
    }

    [Fact]
    public void FechaResolucionAnteriorAlRegistro()
    {
        var incidencia = Nueva();
        incidencia.CambiarEstado(EstadoIncidencia.EnProceso, null, Ahora);
        Assert.Equal("FECHA_RESOLUCION_INVALIDA", Assert.Throws<ValidacionException>(() =>
            incidencia.CambiarEstado(EstadoIncidencia.Resuelta, Ahora.AddMinutes(-1), Ahora)).Codigo);
    }

    [Fact]
    public void UsuarioInactivoNoPuedeSerResponsable()
    {
        var rol = new Rol(CodigosRol.Tecnico, "Técnico", 3, false, AlcanceIncidencias.Todas);
        var usuario = new Usuario("Ana", "ana@example.org", rol);
        usuario.EstablecerActivo(false);
        Assert.Equal("RESPONSABLE_INVALIDO", Assert.Throws<ReglaNegocioException>(() => Nueva().Asignar(usuario)).Codigo);
    }

    [Fact]
    public void SoloAdministradorElimina()
    {
        var incidencia = Nueva();
        Assert.Throws<AccesoDenegadoException>(() => incidencia.Eliminar(false, Guid.NewGuid(), Ahora));
        Assert.False(incidencia.EstaEliminado);
        incidencia.Eliminar(true, Guid.NewGuid(), Ahora);
        Assert.True(incidencia.EstaEliminado);
    }
}
