using IncidentFlow.Api.Controladores;
using IncidentFlow.Application.Comun;
using IncidentFlow.Application.Incidencias;
using IncidentFlow.Application.Seguridad;
using IncidentFlow.Application.Usuarios;
using IncidentFlow.Domain.Excepciones;
using IncidentFlow.Domain.Incidencias;
using IncidentFlow.Domain.Seguridad;
using IncidentFlow.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using Testcontainers.PostgreSql;
using Xunit;

namespace IncidentFlow.Integration.Tests;

public class IncidenciasApiTests
{
    private static readonly DateTime Ahora = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task RegistrarApi_PersisteIncidenciaYCreacion()
    {
        await using var escenario = await Escenario.CrearEscenarioAsync();
        var respuesta = await escenario.Api.Registrar(new("Fallo", "Sin red", "alta"), default);
        var creado = Assert.IsType<CreatedAtActionResult>(respuesta.Result);
        var dto = Assert.IsType<IncidenciaDto>(creado.Value);
        Assert.Equal("alta", dto.Prioridad);
        Assert.Equal(dto.Id, (await escenario.Db.Incidencias.SingleAsync()).Id);
        Assert.Single(await escenario.Db.HistorialCambios.ToListAsync());
        Assert.Equal(dto.Id, (await escenario.Api.Detalle(dto.Id, default)).Id);
        var lista = await escenario.Api.Listar(null, null, null, null, false, null, null, null, default);
        Assert.Equal(1, lista.Total);
    }

    [Fact]
    public async Task ActualizarApi_ModificaBaseYRegistraHistorial()
    {
        await using var escenario = await Escenario.CrearEscenarioAsync();
        var id = await escenario.CrearAsync();
        await escenario.Api.Actualizar(id, new("Otro fallo", "Sin red", "media"), default);
        Assert.Equal("Otro fallo", (await escenario.Db.Incidencias.SingleAsync()).Titulo);
        Assert.Contains(await escenario.Db.HistorialCambios.ToListAsync(), h => h.Campo == "titulo");
        var filtradas = await escenario.Api.Listar(null, "media", null, null, false, null, null, null, default);
        Assert.Equal(1, filtradas.Total);
    }

    [Fact]
    public async Task AsignarApi_RechazaUsuarioNoRegistrado()
    {
        await using var escenario = await Escenario.CrearEscenarioAsync();
        var id = await escenario.CrearAsync();
        Assert.Equal("RESPONSABLE_INVALIDO", (await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            escenario.Api.Asignar(id, new(Guid.NewGuid()), default))).Codigo);
        Assert.Null((await escenario.Db.Incidencias.SingleAsync()).ResponsableId);
    }

    [Fact]
    public async Task EstadoApi_PersisteResolucionYReapertura()
    {
        await using var escenario = await Escenario.CrearEscenarioAsync();
        var id = await escenario.CrearAsync();
        await escenario.Api.CambiarEstado(id, new("en_proceso", null), default);
        await escenario.Api.CambiarEstado(id, new("resuelta", new DateTimeOffset(Ahora)), default);
        Assert.Equal(Ahora, (await escenario.Db.Incidencias.SingleAsync()).FechaResolucion);
        await escenario.Api.CambiarEstado(id, new("cerrada", null), default);
        await escenario.Api.CambiarEstado(id, new("en_proceso", null), default);
        Assert.Null((await escenario.Db.Incidencias.SingleAsync()).FechaResolucion);
        var panel = await escenario.Panel.Obtener(default);
        Assert.Equal(1, panel.Total);
        Assert.Equal(1, panel.Abiertas);
    }

    [Fact]
    public async Task EliminarApi_ExigeAdminYAplicaBorradoLogico()
    {
        await using var escenario = await Escenario.CrearEscenarioAsync();
        var id = await escenario.CrearAsync();
        await Assert.ThrowsAsync<AccesoDenegadoException>(() => escenario.Api.Eliminar(id, default));
        escenario.EsAdmin = true;
        Assert.IsType<NoContentResult>(await escenario.Api.Eliminar(id, default));
        Assert.Empty(await escenario.Db.Incidencias.AsNoTracking().ToListAsync());
        Assert.NotNull((await escenario.Db.Incidencias.IgnoreQueryFilters().SingleAsync()).EliminadoEn);
    }

    private sealed class Escenario : IAsyncDisposable
    {
        private readonly Guid _autor = Guid.NewGuid();
        private readonly Rol _rolAdmin = new(CodigosRol.Administrador, "Administrador", 2, true, AlcanceIncidencias.Todas);
        private readonly Rol _rolTecnico = new(CodigosRol.Tecnico, "Técnico", 3, false, AlcanceIncidencias.Todas);
        private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

        public static async Task<Escenario> CrearEscenarioAsync()
        {
            var escenario = new Escenario();
            await escenario._postgres.StartAsync();
            await escenario.InicializarAsync();
            return escenario;
        }

        private async Task InicializarAsync()
        {
            Db = new IncidentFlowDbContext(new DbContextOptionsBuilder<IncidentFlowDbContext>()
                .UseNpgsql(_postgres.GetConnectionString(), pg =>
                    pg.MigrationsHistoryTable(Esquemas.TablaMigraciones, Esquemas.Sistema))
                .UseSnakeCaseNamingConvention().Options);
            await Db.Database.MigrateAsync();
            var usuario = new Usuario("Marco", "marco@example.org", _rolTecnico) { Id = _autor };
            usuario.CambiarClave("hash-de-prueba");
            Db.Add(_rolTecnico);
            Db.Add(usuario);
            await Db.SaveChangesAsync();

            var tipo = typeof(IncidentFlowDbContext).Assembly.GetType(
                "IncidentFlow.Infrastructure.Persistencia.Repositorios.RepositorioIncidencias")!;
            var repositorio = (IRepositorioIncidencias)Activator.CreateInstance(tipo, Db)!;
            var usuarios = new Mock<IRepositorioUsuarios>();
            usuarios.Setup(r => r.ObtenerAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Usuario?)null);
            var permisos = new Mock<IServicioPermisos>();
            permisos.Setup(p => p.ObtenerAsync(_autor, It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => new PermisosUsuario(_autor, EsAdmin ? _rolAdmin : _rolTecnico,
                    false, new Dictionary<string, Accion>(), []));
            var unidad = new Mock<IUnidadDeTrabajo>();
            unidad.Setup(u => u.GuardarAsync(It.IsAny<CancellationToken>()))
                .Returns((CancellationToken ct) => Db.SaveChangesAsync(ct));
            var actual = new Mock<IUsuarioActual>();
            actual.SetupGet(a => a.UsuarioId).Returns(_autor);
            var gestor = new GestorIncidencias(repositorio, usuarios.Object, permisos.Object,
                unidad.Object, actual.Object, new RelojFijo());
            Api = new IncidenciasController(gestor);
            Panel = new PanelController(gestor);
        }

        public IncidentFlowDbContext Db { get; private set; } = null!;
        public IncidenciasController Api { get; private set; } = null!;
        public PanelController Panel { get; private set; } = null!;
        public bool EsAdmin { get; set; }

        public async Task<Guid> CrearAsync()
        {
            var respuesta = await Api.Registrar(new("Fallo", "", "media"), default);
            return Assert.IsType<IncidenciaDto>(Assert.IsType<CreatedAtActionResult>(respuesta.Result).Value).Id;
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await _postgres.DisposeAsync();
        }
    }

    private sealed class RelojFijo : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(Ahora);
    }
}
