using IncidentFlow.Application.Comun;
using IncidentFlow.Application.Configuracion;
using IncidentFlow.Application.Seguridad;
using IncidentFlow.Application.Usuarios;
using IncidentFlow.Domain.Excepciones;
using IncidentFlow.Domain.Seguridad;
using Moq;
using Xunit;

namespace IncidentFlow.Unit.Tests;

public class AutenticacionTests
{
    private readonly Mock<IRepositorioUsuarios> _usuarios = new();
    private readonly Mock<IRepositorioRoles> _roles = new();
    private readonly Mock<IRepositorioSesiones> _sesiones = new();
    private readonly Mock<IHasherClaves> _hasher = new();
    private readonly Mock<IGeneradorSecretos> _secretos = new();
    private readonly Mock<INotificadorCorreo> _correo = new();
    private readonly Mock<ILimitadorAcceso> _limitador = new();
    private readonly Mock<IUnidadDeTrabajo> _unidad = new();
    private readonly Mock<IParametrosSistema> _parametros = new();
    private readonly Mock<IRegistroEventos> _eventos = new();
    private readonly Mock<IValidadorSesiones> _validador = new();
    private readonly Mock<IUsuarioActual> _actual = new();
    private static readonly DateTime Ahora = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Registro_CreaUsuarioConClaveTemporal()
    {
        ConfigurarRegistro(false);
        var servicio = CrearServicio();
        await servicio.RegistrarAsync(new("Ana", " ANA@EXAMPLE.ORG "), default);
        _usuarios.Verify(u => u.Agregar(It.Is<Usuario>(x => x.Correo == "ana@example.org" && x.DebeCambiarClave)), Times.Once);
        _unidad.Verify(u => u.GuardarAsync(It.IsAny<CancellationToken>()), Times.Once);
        _correo.Verify(c => c.ClaveTemporal(It.IsAny<Usuario>(), "Clave123", false, 24), Times.Once);
    }

    [Fact]
    public async Task RegistroDuplicado_NoRevelaCuentaNiLaDuplica()
    {
        ConfigurarRegistro(true);
        var servicio = CrearServicio();
        var respuesta = await servicio.RegistrarAsync(new("Ana", "ana@example.org"), default);
        Assert.Contains("Si el correo es válido", respuesta.Mensaje);
        _usuarios.Verify(u => u.Agregar(It.IsAny<Usuario>()), Times.Never);
        _correo.Verify(c => c.ClaveTemporal(It.IsAny<Usuario>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task LoginCorreoDesconocido_RechazaYSimulaHash()
    {
        var servicio = CrearServicio();
        var error = await Assert.ThrowsAsync<NoAutenticadoException>(() =>
            servicio.IniciarSesionAsync(new("nadie@example.org", "Clave123", null, null), default));
        Assert.Equal("CREDENCIALES_INVALIDAS", error.Codigo);
        _hasher.Verify(h => h.SimularVerificacion("Clave123"), Times.Once);
        _limitador.Verify(l => l.RegistrarFalloAsync("nadie@example.org", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CierreDeSesion_RevocaEInvalida()
    {
        var usuarioId = Guid.NewGuid();
        var sesion = new Sesion(usuarioId, null, null, null, null, Ahora, Ahora.AddHours(1));
        _actual.SetupGet(a => a.UsuarioId).Returns(usuarioId);
        _sesiones.Setup(s => s.ObtenerAsync(sesion.Id, It.IsAny<CancellationToken>())).ReturnsAsync(sesion);
        var servicio = new ServicioSesiones(_sesiones.Object, _validador.Object, _unidad.Object, _actual.Object, new RelojFijo());
        await servicio.CerrarPropiaAsync(sesion.Id, default);
        Assert.False(sesion.EstaActiva(Ahora));
        _validador.Verify(v => v.Invalidar(sesion.Id), Times.Once);
    }

    private void ConfigurarRegistro(bool existe)
    {
        _roles.Setup(r => r.PorCodigoAsync(CodigosRol.Usuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Rol(CodigosRol.Usuario, "Usuario", 4, false, AlcanceIncidencias.Propias));
        _limitador.Setup(l => l.RegistrarSolicitudAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _parametros.Setup(p => p.ObtenerAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new ParametrosSistema(
            5, 10, [1, 5], 1, 100, TimeSpan.FromMinutes(15), TimeSpan.FromHours(1), 3, 24, 15, 3));
        _secretos.Setup(s => s.ClaveTemporal()).Returns("Clave123");
        _hasher.Setup(h => h.Hash("Clave123")).Returns("hash-de-prueba");
        _usuarios.Setup(u => u.ExisteCorreoAsync("ana@example.org", null, It.IsAny<CancellationToken>())).ReturnsAsync(existe);
    }

    private ServicioAutenticacion CrearServicio() => new(
        _usuarios.Object, _roles.Object, _sesiones.Object,
        new ServicioSesiones(_sesiones.Object, _validador.Object, _unidad.Object, _actual.Object, new RelojFijo()),
        Mock.Of<IServicioPermisos>(), _hasher.Object, _secretos.Object, Mock.Of<IEmisorTokenAcceso>(),
        _correo.Object, _limitador.Object, _eventos.Object, _parametros.Object, _unidad.Object,
        _actual.Object, new RelojFijo());

    private sealed class RelojFijo : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(Ahora);
    }
}
