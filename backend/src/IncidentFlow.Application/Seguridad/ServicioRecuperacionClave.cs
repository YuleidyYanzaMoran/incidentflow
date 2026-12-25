using IncidentFlow.Application.Comun;
using IncidentFlow.Application.Configuracion;
using IncidentFlow.Application.Usuarios;
using IncidentFlow.Domain.Excepciones;
using IncidentFlow.Domain.Seguridad;

namespace IncidentFlow.Application.Seguridad;

/// <summary>Recuperación de clave por autoservicio, con un código de un solo uso enviado al correo.</summary>
public sealed class ServicioRecuperacionClave(
    IRepositorioUsuarios usuarios,
    IRepositorioRecuperaciones recuperaciones,
    ServicioSesiones sesiones,
    IServicioPermisos permisos,
    IHasherClaves hasher,
    IGeneradorSecretos secretos,
    INotificadorCorreo correo,
    ILimitadorAcceso limitador,
    IRegistroEventos eventos,
    IParametrosSistema parametros,
    IUnidadDeTrabajo unidad,
    IUsuarioActual actual,
    TimeProvider reloj)
{
    private const int MaximoPorHora = 5;
    private static readonly TimeSpan EsperaEntreSolicitudes = TimeSpan.FromMinutes(2);

    /// <summary>Responde lo mismo en todos los casos; el motivo real solo queda en la auditoría.</summary>
    public async Task<RecuperacionSolicitadaDto> SolicitarAsync(SolicitudRecuperacion solicitud, CancellationToken ct)
    {
        var id = Guid.CreateVersion7();
        var respuesta = new RecuperacionSolicitadaDto(id, "Si el correo pertenece a una cuenta activa, enviamos un código de verificación.");
        var direccion = Usuario.NormalizarCorreo(solicitud.Correo)
            ?? throw new ValidacionException("El correo electrónico no es válido.");

        if (!await limitador.RegistrarSolicitudAsync(ct))
            return Rechazar("cupo por IP agotado", null);

        var usuario = await usuarios.PorCorreoAsync(direccion, ct);
        if (usuario is null)
            return Rechazar("el correo no tiene cuenta", null);
        if (!usuario.Activo)
            return Rechazar("usuario inactivo", usuario.Id);

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var recientes = await recuperaciones.RecientesAsync(usuario.Id, ahora.AddHours(-1), ct);
        if (recientes.Count >= MaximoPorHora || recientes.Any(r => r.FechaCreacion > ahora - EsperaEntreSolicitudes))
            return Rechazar("demasiadas solicitudes para la cuenta", usuario.Id);

        // Solo vale el último código pedido.
        recientes.ForEach(r => { if (r.UsadaEn is null) r.Anular(ahora); });

        var minutos = (await parametros.ObtenerAsync(ct)).CodigoMinutos;
        var codigo = secretos.CodigoRecuperacion();
        recuperaciones.Agregar(new RecuperacionClave(
            id, usuario.Id, secretos.HashCodigo(id, codigo), ahora, ahora.AddMinutes(minutos), actual.Ip, Recortar(actual.AgenteUsuario)));
        await unidad.GuardarAsync(ct);

        correo.CodigoRecuperacion(usuario, codigo, minutos);
        eventos.Acceso("Recuperación de clave: código enviado", true, usuario.Id, direccion);
        return respuesta;

        RecuperacionSolicitadaDto Rechazar(string motivo, Guid? usuarioId)
        {
            eventos.Acceso($"Recuperación de clave: código no enviado ({motivo})", false, usuarioId, direccion);
            return respuesta;
        }
    }

    public async Task ConfirmarAsync(ConfirmacionRecuperacion confirmacion, CancellationToken ct)
    {
        await limitador.ExigirSinBloqueoAsync(null, ct);
        // La clave se valida primero para que un error de formato no gaste un intento del código.
        PoliticaClave.Validar(confirmacion.ClaveNueva);

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var maximo = (await parametros.ObtenerAsync(ct)).CodigoIntentos;
        var solicitud = await recuperaciones.ObtenerAsync(confirmacion.SolicitudId, ct);

        // El intento se consume antes de comparar: varias peticiones a la vez no obtienen intentos extra.
        var valido = solicitud is not null
            && solicitud.Usuario is { Activo: true, EstaEliminado: false }
            && await recuperaciones.ConsumirIntentoAsync(solicitud.Id, maximo, ahora, ct)
            && secretos.CodigoCorrecto(solicitud.Id, confirmacion.Codigo, solicitud.HashCodigo)
            && await recuperaciones.MarcarUsadaAsync(solicitud.Id, ahora, ct);
        if (!valido)
        {
            await limitador.RegistrarFalloAsync(null, ct);
            eventos.Acceso("Recuperación de clave: confirmación rechazada", false, solicitud?.UsuarioId, solicitud?.Usuario?.Correo);
            throw new ValidacionException("El código es inválido o venció. Solicite uno nuevo.", "CODIGO_INVALIDO");
        }

        var usuario = solicitud!.Usuario;
        usuario.CambiarClave(hasher.Hash(confirmacion.ClaveNueva!));
        await sesiones.RevocarTodasAsync(usuario.Id, "Recuperación de contraseña", null, ct);
        permisos.Invalidar();
        await limitador.RegistrarExitoAsync(usuario.Correo, ct);
        correo.ClaveCambiada(usuario);
        eventos.Acceso("Recuperación de clave completada", true, usuario.Id, usuario.Correo);
    }

    private static string? Recortar(string? valor) => valor is { Length: > 500 } ? valor[..500] : valor;
}
