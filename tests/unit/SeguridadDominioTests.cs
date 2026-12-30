using IncidentFlow.Domain.Excepciones;
using IncidentFlow.Domain.Seguridad;
using Xunit;

namespace IncidentFlow.Unit.Tests;

public class SeguridadDominioTests
{
    // =========================
    // PRUEBAS DE ROL
    // =========================

    [Fact]
    public void Rol_SuperAdminPuedeGestionarCualquierNivel()
    {
        var superAdmin = new Rol(
            CodigosRol.SuperAdmin, "Superadministrador", 1, true,
            AlcanceIncidencias.Todas);

        var usuario = new Rol(
            CodigosRol.Usuario, "Usuario", 4, false,
            AlcanceIncidencias.Propias);

        Assert.True(superAdmin.EsSuperAdmin);
        Assert.True(superAdmin.PuedeGestionar(usuario));
    }

    [Fact]
    public void Rol_AdministradorSoloGestionaNivelesInferiores()
    {
        var administrador = new Rol(
            CodigosRol.Administrador, "Administrador", 2, true,
            AlcanceIncidencias.Todas);

        var tecnico = new Rol(
            CodigosRol.Tecnico, "Técnico", 3, false,
            AlcanceIncidencias.Todas);

        var otroAdministrador = new Rol(
            "admin2", "Otro administrador", 2, true,
            AlcanceIncidencias.Todas);

        Assert.True(administrador.PuedeGestionar(tecnico));
        Assert.False(administrador.PuedeGestionar(otroAdministrador));
    }

    [Fact]
    public void Rol_NoAdministrativoNoPuedeGestionarOtrosRoles()
    {
        var tecnico = new Rol(
            CodigosRol.Tecnico, "Técnico", 3, false,
            AlcanceIncidencias.Todas);

        var usuario = new Rol(
            CodigosRol.Usuario, "Usuario", 4, false,
            AlcanceIncidencias.Propias);

        Assert.False(tecnico.PuedeGestionar(usuario));
    }

    [Fact]
    public void Rol_NoPermiteModificarSuperAdmin()
    {
        var rol = new Rol(
            CodigosRol.SuperAdmin, "Superadministrador", 1, true,
            AlcanceIncidencias.Todas);

        Assert.Throws<ReglaNegocioException>(() =>
            rol.Actualizar("Nuevo nombre", 1, AlcanceIncidencias.Propias));
    }

    [Fact]
    public void RolSistema_NoPermiteCambiarNivel()
    {
        var rol = new Rol(
            CodigosRol.Administrador, "Administrador", 2, true,
            AlcanceIncidencias.Todas, true);

        Assert.Throws<ReglaNegocioException>(() =>
            rol.Actualizar("Administrador", 3, AlcanceIncidencias.Todas));
    }

    [Fact]
    public void RolSistema_PermiteActualizarSinCambiarNivel()
    {
        var rol = new Rol(
            CodigosRol.Administrador, "Administrador", 2, true,
            AlcanceIncidencias.Todas, true);

        rol.Actualizar("  Administrador principal  ", 2, AlcanceIncidencias.Propias);

        Assert.Equal("Administrador principal", rol.Nombre);
        Assert.Equal(2, rol.Nivel);
        Assert.Equal(AlcanceIncidencias.Propias, rol.AlcanceIncidencias);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rol_RechazaNombreVacio(string? nombre)
    {
        Assert.Throws<ValidacionException>(() =>
            new Rol("personalizado", nombre, 3, false, AlcanceIncidencias.Propias));
    }

    [Fact]
    public void Rol_RechazaNombreMayorA50Caracteres()
    {
        Assert.Throws<ValidacionException>(() =>
            new Rol("personalizado", new string('A', 51), 3, false,
                AlcanceIncidencias.Propias));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(100)]
    public void Rol_RechazaNivelFueraDelRangoPermitido(int nivel)
    {
        Assert.Throws<ValidacionException>(() =>
            new Rol("personalizado", "Personalizado", nivel, false,
                AlcanceIncidencias.Propias));
    }

    [Fact]
    public void Rol_ValidaPermisoNingunoSinExigirAcciones()
    {
        var rol = new Rol(
            CodigosRol.Usuario, "Usuario", 4, false,
            AlcanceIncidencias.Propias);

        var modulo = new Modulo(
            "general", "General", "ajustes", true, 1,
            AmbitoModulo.General, Accion.Ninguna);

        rol.ValidarPermiso(modulo, Accion.Ninguna);
    }

    [Fact]
    public void Rol_RechazaAccionesNoAdmitidasPorModulo()
    {
        var rol = new Rol(
            CodigosRol.Administrador, "Administrador", 2, true,
            AlcanceIncidencias.Todas);

        var modulo = new Modulo(
            "general", "General", "ajustes", true, 1,
            AmbitoModulo.General, Accion.Lectura);

        Assert.Throws<ValidacionException>(() =>
            rol.ValidarPermiso(modulo, Accion.Eliminacion));
    }

    [Fact]
    public void Rol_ModuloSuperadminEsExclusivo()
    {
        var rol = new Rol(
            CodigosRol.Administrador, "Administrador", 2, true,
            AlcanceIncidencias.Todas);

        var modulo = new Modulo(
            "configuracion", "Configuración", "ajustes", true, 1,
            AmbitoModulo.Superadmin, Accion.Todas);

        Assert.Throws<ReglaNegocioException>(() =>
            rol.ValidarPermiso(modulo, Accion.Lectura));
    }

    [Fact]
    public void Rol_ModuloAdministrativoRequiereRolAdministrativo()
    {
        var rol = new Rol(
            CodigosRol.Tecnico, "Técnico", 3, false,
            AlcanceIncidencias.Todas);

        var modulo = new Modulo(
            "usuarios", "Usuarios", "usuarios", true, 1,
            AmbitoModulo.Administrativo, Accion.Todas);

        Assert.Throws<ReglaNegocioException>(() =>
            rol.ValidarPermiso(modulo, Accion.Lectura));
    }

    [Fact]
    public void Rol_EliminarIncidenciasRequiereAdministrativo()
    {
        var rol = new Rol(
            CodigosRol.Tecnico, "Técnico", 3, false,
            AlcanceIncidencias.Todas);

        var modulo = new Modulo(
            CodigosModulo.Incidencias, "Incidencias", "incidencia", true, 1,
            AmbitoModulo.General, Accion.Todas);

        Assert.Throws<ReglaNegocioException>(() =>
            rol.ValidarPermiso(modulo, Accion.Eliminacion));
    }

    [Fact]
    public void Rol_AdministrativoPuedeRecibirPermisosDeEliminacion()
    {
        var rol = new Rol(
            CodigosRol.Administrador, "Administrador", 2, true,
            AlcanceIncidencias.Todas);

        var modulo = new Modulo(
            CodigosModulo.Incidencias, "Incidencias", "incidencia", true, 1,
            AmbitoModulo.General, Accion.Todas);

        rol.ValidarPermiso(modulo, Accion.Eliminacion);
    }

    // =========================
    // PRUEBAS DE SESION
    // =========================

    private static readonly DateTime Ahora =
        new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    private static Sesion NuevaSesion() =>
        new(Guid.NewGuid(), "equipo-01", "Equipo de prueba",
            "127.0.0.1", "Agente de prueba", Ahora, Ahora.AddHours(1));

    [Fact]
    public void Sesion_EstaActivaAntesDeExpirar()
    {
        var sesion = NuevaSesion();

        Assert.True(sesion.EstaActiva(Ahora));
        Assert.True(sesion.EstaActiva(Ahora.AddMinutes(30)));
    }

    [Fact]
    public void Sesion_ExpiradaNoEstaActiva()
    {
        var sesion = NuevaSesion();

        Assert.False(sesion.EstaActiva(Ahora.AddHours(1)));
        Assert.False(sesion.EstaActiva(Ahora.AddHours(2)));
    }

    [Fact]
    public void Sesion_RegistrarUsoActualizaFechaExpiracionEIp()
    {
        var sesion = NuevaSesion();
        var nuevoUso = Ahora.AddMinutes(20);
        var nuevaExpiracion = Ahora.AddHours(2);

        sesion.RegistrarUso(nuevoUso, nuevaExpiracion, "192.168.1.10");

        Assert.Equal(nuevoUso, sesion.UltimoUso);
        Assert.Equal(nuevaExpiracion, sesion.ExpiraEn);
        Assert.Equal("192.168.1.10", sesion.Ip);
    }

    [Fact]
    public void Sesion_RegistrarUsoConservaIpCuandoEsNula()
    {
        var sesion = NuevaSesion();
        var ipOriginal = sesion.Ip;

        sesion.RegistrarUso(
            Ahora.AddMinutes(10),
            Ahora.AddHours(2),
            null);

        Assert.Equal(ipOriginal, sesion.Ip);
    }

    [Fact]
    public void Sesion_RevocarLaDesactivaYRegistraMotivo()
    {
        var sesion = NuevaSesion();

        sesion.Revocar(Ahora, "Cierre de sesión");

        Assert.False(sesion.EstaActiva(Ahora));
        Assert.Equal(Ahora, sesion.RevocadaEn);
        Assert.Equal("Cierre de sesión", sesion.MotivoRevocacion);
    }

    [Fact]
    public void Sesion_SegundaRevocacionNoModificaLaPrimera()
    {
        var sesion = NuevaSesion();
        var primerMotivo = "Cierre de sesión";
        var segundaFecha = Ahora.AddMinutes(5);

        sesion.Revocar(Ahora, primerMotivo);
        sesion.Revocar(segundaFecha, "Revocación posterior");

        Assert.Equal(Ahora, sesion.RevocadaEn);
        Assert.Equal(primerMotivo, sesion.MotivoRevocacion);
    }
}
