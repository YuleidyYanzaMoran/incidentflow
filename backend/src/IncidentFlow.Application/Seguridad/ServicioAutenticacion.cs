using IncidentFlow.Application.Comun;
using IncidentFlow.Application.Configuracion;
using IncidentFlow.Application.Usuarios;
using IncidentFlow.Domain.Excepciones;
using IncidentFlow.Domain.Seguridad;

namespace IncidentFlow.Application.Seguridad;

/// <summary>Registro, inicio y cierre de sesión, renovación de tokens y cambio de clave (RF01, RF02).</summary>
public sealed class ServicioAutenticacion(
    IRepositorioUsuarios usuarios,
    IRepositorioRoles roles,
    IRepositorioSesiones sesiones,
    ServicioSesiones servicioSesiones,
    IServicioPermisos permisos,
    IHasherClaves hasher,
    IGeneradorSecretos secretos,
    IEmisorTokenAcceso emisor,
    INotificadorCorreo correo,
    ILimitadorAcceso limitador,
    IRegistroEventos eventos,
    IParametrosSistema parametros,
    IUnidadDeTrabajo unidad,
    IUsuarioActual actual,
    TimeProvider reloj)
{
    /// <summary>
    /// Dos pestañas pueden renovar a la vez con la misma cookie. Dentro de este margen, repetir un
    /// token no se considera robo.
    /// </summary>
    private static readonly TimeSpan ToleranciaReutilizacion = TimeSpan.FromSeconds(10);

    private const string CredencialesInvalidas = "Correo o contraseña incorrectos.";

    /// <summary>La respuesta es la misma exista o no el correo, para no revelar qué cuentas hay.</summary>
    public async Task<MensajeDto> RegistrarAsync(SolicitudRegistro solicitud, CancellationToken ct)
    {
        var respuesta = new MensajeDto("Si el correo es válido y no tiene una cuenta, recibirá su usuario y una contraseña temporal.");
        var rol = await roles.PorCodigoAsync(CodigosRol.Usuario, ct)
            ?? throw new InvalidOperationException("Falta el rol 'usuario'.");
        var usuario = new Usuario(solicitud.Nombre, solicitud.Correo, rol);

        if (!await limitador.RegistrarSolicitudAsync(ct))
        {
            eventos.Acceso("Registro rechazado: cupo por IP agotado", false, correo: usuario.Correo);
            return respuesta;
        }

        // El hash se calcula siempre: así el tiempo de respuesta no delata si el correo existe.
        var vigencia = (await parametros.ObtenerAsync(ct)).ClaveTemporalHoras;
        var clave = secretos.ClaveTemporal();
        usuario.AsignarClaveTemporal(hasher.Hash(clave), Ahora.AddHours(vigencia));

        if (await usuarios.ExisteCorreoAsync(usuario.Correo, null, ct))
        {
            eventos.Acceso("Registro rechazado: el correo ya tiene cuenta", false, correo: usuario.Correo);
            return respuesta;
        }

        usuarios.Agregar(usuario);
        await unidad.GuardarAsync(ct);
        correo.ClaveTemporal(usuario, clave, esRestablecimiento: false, vigencia);
        eventos.Acceso("Registro de usuario", true, usuario.Id, usuario.Correo);
        return respuesta;
    }

    public async Task<TokensEmitidos> IniciarSesionAsync(SolicitudLogin solicitud, CancellationToken ct)
    {
        var direccion = Usuario.NormalizarCorreo(solicitud.Correo);
        await limitador.ExigirSinBloqueoAsync(direccion, ct);

        var clave = solicitud.Clave ?? string.Empty;
        // Una clave enorme solo serviría para gastar memoria en Argon2id.
        if (clave.Length > PoliticaClave.LongitudMaxima)
            clave = string.Empty;

        var usuario = direccion is null ? null : await usuarios.PorCorreoAsync(direccion, ct);
        bool valida;
        if (usuario is null)
        {
            hasher.SimularVerificacion(clave);
            valida = false;
        }
        else
        {
            valida = hasher.Verificar(clave, usuario.HashContrasena);
        }

        if (!valida)
        {
            await limitador.RegistrarFalloAsync(direccion, ct);
            eventos.Acceso("Inicio de sesión fallido", false, usuario?.Id, direccion);
            throw new NoAutenticadoException(CredencialesInvalidas, "CREDENCIALES_INVALIDAS");
        }

        if (!usuario!.Activo)
        {
            eventos.Acceso("Inicio de sesión rechazado: usuario inactivo", false, usuario.Id, direccion);
            throw new NoAutenticadoException("El usuario está inactivo. Contacte a un administrador.", "USUARIO_INACTIVO");
        }
        if (usuario.ClaveTemporalVencida(Ahora))
        {
            eventos.Acceso("Inicio de sesión rechazado: clave temporal vencida", false, usuario.Id, direccion);
            throw new NoAutenticadoException(
                "La contraseña temporal venció. Use la opción de recuperar contraseña.", "CLAVE_TEMPORAL_VENCIDA");
        }

        await limitador.RegistrarExitoAsync(usuario.Correo, ct);

        var ajustes = await parametros.ObtenerAsync(ct);
        var expira = Ahora + ajustes.DuracionSesion;
        var sesion = await servicioSesiones.AbrirAsync(
            usuario.Id, solicitud.DispositivoId, solicitud.DispositivoNombre, expira, ajustes.SesionesPorUsuario, ct);
        var (valor, token) = CrearTokenRefresco(sesion.Id, expira);
        sesiones.Agregar(token);
        await unidad.GuardarAsync(ct);

        eventos.Acceso("Inicio de sesión", true, usuario.Id, direccion);
        return await EmitirAsync(usuario, sesion, valor, token, ajustes, ct);
    }

    public async Task<TokensEmitidos> RenovarAsync(string? tokenRefresco, CancellationToken ct)
    {
        const string sesionTerminada = "La sesión terminó. Inicie sesión de nuevo.";
        var token = string.IsNullOrEmpty(tokenRefresco)
            ? null
            : await sesiones.BuscarTokenAsync(secretos.HashToken(tokenRefresco), ct);
        if (token is null)
            throw new NoAutenticadoException(sesionTerminada, "SESION_CERRADA");

        var sesion = token.Sesion;
        var usuario = sesion.Usuario;
        if (!sesion.EstaActiva(Ahora) || token.ExpiraEn <= Ahora)
            throw new NoAutenticadoException(sesion.MotivoRevocacion ?? sesionTerminada, "SESION_CERRADA");

        if (token.UsadoEn is { } usadoEn)
        {
            if (Ahora - usadoEn <= ToleranciaReutilizacion)
                throw RenovacionEnCurso();
            await servicioSesiones.RevocarAsync(sesion, "Se reutilizó un token de refresco", ct);
            eventos.Acceso("Sesión cerrada: se reutilizó un token de refresco", false, usuario.Id, usuario.Correo);
            throw new NoAutenticadoException(sesionTerminada, "SESION_CERRADA");
        }

        if (!usuario.Activo || usuario.EstaEliminado || usuario.ClaveTemporalVencida(Ahora))
        {
            await servicioSesiones.RevocarAsync(sesion, "El usuario ya no puede acceder", ct);
            throw new NoAutenticadoException(sesionTerminada, "SESION_CERRADA");
        }

        var ajustes = await parametros.ObtenerAsync(ct);
        var expira = Ahora + ajustes.DuracionSesion;
        var (valor, nuevo) = CrearTokenRefresco(sesion.Id, expira);
        await unidad.EnTransaccionAsync(async () =>
        {
            sesiones.Agregar(nuevo);
            sesion.RegistrarUso(Ahora, expira, actual.Ip);
            await unidad.GuardarAsync(ct);
            if (!await sesiones.MarcarUsadoAsync(token.Id, nuevo.Id, Ahora, ct))
                throw RenovacionEnCurso();
        }, ct);

        return await EmitirAsync(usuario, sesion, valor, nuevo, ajustes, ct);
    }

    /// <summary>Cierra la sesión de esta cookie. No falla si ya estaba cerrada.</summary>
    public async Task CerrarSesionAsync(string? tokenRefresco, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(tokenRefresco))
            return;
        var token = await sesiones.BuscarTokenAsync(secretos.HashToken(tokenRefresco), ct);
        if (token is null || token.Sesion.RevocadaEn is not null)
            return;
        await servicioSesiones.RevocarAsync(token.Sesion, "Cierre de sesión", ct);
        eventos.Acceso("Cierre de sesión", true, token.Sesion.UsuarioId, token.Sesion.Usuario.Correo);
    }

    public async Task CambiarClaveAsync(SolicitudCambioClave solicitud, CancellationToken ct)
    {
        var usuario = await usuarios.ObtenerAsync(actual.ExigirId(), ct)
            ?? throw new NoAutenticadoException("Debe iniciar sesión.");
        await limitador.ExigirSinBloqueoAsync(usuario.Correo, ct);
        PoliticaClave.Validar(solicitud.ClaveNueva);

        if (solicitud.ClaveActual is not { Length: > 0 and <= PoliticaClave.LongitudMaxima } claveActual
            || !hasher.Verificar(claveActual, usuario.HashContrasena))
        {
            await limitador.RegistrarFalloAsync(usuario.Correo, ct);
            throw new ValidacionException("La contraseña actual no es correcta.", "CLAVE_ACTUAL_INCORRECTA");
        }
        if (claveActual == solicitud.ClaveNueva)
            throw new ValidacionException("La contraseña nueva debe ser distinta de la actual.");

        usuario.CambiarClave(hasher.Hash(solicitud.ClaveNueva!));
        await servicioSesiones.RevocarTodasAsync(usuario.Id, "Cambio de contraseña", actual.SesionId, ct);
        permisos.Invalidar();
        correo.ClaveCambiada(usuario);
        eventos.Acceso("Cambio de contraseña", true, usuario.Id, usuario.Correo);
    }

    public async Task<PerfilDto> PerfilAsync(CancellationToken ct)
    {
        var usuario = await usuarios.ObtenerAsync(actual.ExigirId(), ct)
            ?? throw new NoAutenticadoException("Debe iniciar sesión.");
        return await CrearPerfilAsync(usuario, ct);
    }

    private DateTime Ahora => reloj.GetUtcNow().UtcDateTime;

    private static ReglaNegocioException RenovacionEnCurso() =>
        new("La sesión ya se está renovando en otra pestaña.", "RENOVACION_EN_CURSO");

    private (string Valor, TokenRefresco Token) CrearTokenRefresco(Guid sesionId, DateTime expira)
    {
        var valor = secretos.TokenRefresco();
        return (valor, new TokenRefresco(sesionId, secretos.HashToken(valor), expira));
    }

    private async Task<TokensEmitidos> EmitirAsync(
        Usuario usuario, Sesion sesion, string valorRefresco, TokenRefresco refresco, ParametrosSistema ajustes, CancellationToken ct)
    {
        var expira = Ahora + ajustes.TokenAcceso;
        return new TokensEmitidos(
            emisor.Emitir(usuario, sesion.Id, expira), expira, valorRefresco, refresco.ExpiraEn, await CrearPerfilAsync(usuario, ct));
    }

    private async Task<PerfilDto> CrearPerfilAsync(Usuario usuario, CancellationToken ct)
    {
        var vigentes = await permisos.ObtenerAsync(usuario.Id, ct);
        return new PerfilDto(
            usuario.Id, usuario.Nombre, usuario.Correo, usuario.Rol.Codigo, usuario.Rol.Nombre, usuario.Rol.EsAdministrativo, usuario.DebeCambiarClave,
            [.. (vigentes?.Modulos ?? new Dictionary<string, Accion>()).Select(m => PermisoDto.Desde(m.Key, m.Value))],
            vigentes?.Menu ?? []);
    }
}
