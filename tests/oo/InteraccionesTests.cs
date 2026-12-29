using IncidentFlow.Domain.Excepciones;
using IncidentFlow.Domain.Incidencias;
using IncidentFlow.Domain.Seguridad;
using Xunit;

namespace IncidentFlow.Oo.Tests;

public class InteraccionesTests
{
    private static readonly DateTime Ahora = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void IncidenciaUsuarioRol_AsignacionRequiereRolHabilitado()
    {
        var incidencia = new Incidencia("Fallo", "", Prioridad.Alta, Guid.NewGuid(), Ahora);
        var usuario = new Usuario("Ana", "ana@example.org", new Rol(CodigosRol.Usuario, "Usuario", 4, false, AlcanceIncidencias.Propias));
        usuario.CambiarClave("hash-de-prueba");
        PoliticaClave.Validar("Clave123");
        Assert.Throws<ValidacionException>(() => PoliticaClave.Validar("debil"));
        Assert.Equal("ana@example.org", usuario.Correo);
        Assert.False(usuario.DebeCambiarClave);
        Assert.Equal("RESPONSABLE_INVALIDO", Assert.Throws<ReglaNegocioException>(() => incidencia.Asignar(usuario)).Codigo);
        usuario.CambiarRol(new Rol(CodigosRol.Tecnico, "Técnico", 3, false, AlcanceIncidencias.Todas));
        Assert.Single(incidencia.Asignar(usuario));
        Assert.Equal(usuario.Id, incidencia.ResponsableId);
    }

    [Fact]
    public void Incidencia_EstadosYCierreConReapertura()
    {
        var incidencia = new Incidencia("Fallo", "", Prioridad.Media, Guid.NewGuid(), Ahora);
        incidencia.CambiarEstado(EstadoIncidencia.EnProceso, null, Ahora);
        incidencia.CambiarEstado(EstadoIncidencia.Resuelta, Ahora, Ahora);
        incidencia.CambiarEstado(EstadoIncidencia.Cerrada, null, Ahora);
        Assert.Throws<ReglaNegocioException>(() => incidencia.Asignar(null));
        incidencia.CambiarEstado(EstadoIncidencia.EnProceso, null, Ahora.AddMinutes(1));
        Assert.Null(incidencia.FechaResolucion);
        Assert.Single(incidencia.ActualizarDatos("Reabierta", "", Prioridad.Media));
    }

    [Fact]
    public void IncidenciaHistorial_ConservaValoresDeCambio()
    {
        var autor = Guid.NewGuid();
        var incidencia = new Incidencia("Antes", "", Prioridad.Baja, autor, Ahora);
        var cambio = Assert.Single(incidencia.ActualizarDatos("Después", "", Prioridad.Baja));
        var historial = new HistorialCambio(incidencia.Id, autor, AccionHistorial.Actualizacion, cambio, Ahora);
        Assert.Equal(incidencia.Id, historial.IncidenciaId);
        Assert.Equal("titulo", historial.Campo);
        Assert.Equal("Antes", historial.ValorAnterior);
        Assert.Equal("Después", historial.ValorNuevo);
    }
}
