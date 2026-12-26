using IncidentFlow.Application.Configuracion;
using IncidentFlow.Application.Seguridad;
using IncidentFlow.Domain.Configuracion;
using IncidentFlow.Domain.Seguridad;
using IncidentFlow.Infrastructure.Auditoria;
using IncidentFlow.Infrastructure.Correo;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IncidentFlow.Infrastructure.Persistencia;

public sealed class OpcionesSuperAdmin
{
    public const string Seccion = "SuperAdmin";
    public string Nombre { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
}

/// <summary>
/// Aplica las migraciones y carga módulos, roles, plantilla, parámetros y superusuario. Solo inserta
/// lo que falta: nunca sobrescribe ni recupera lo que el superadministrador cambió o eliminó.
/// </summary>
internal sealed class CargaInicial(
    IncidentFlowDbContext db, AuditoriaDbContext auditoria, IParametrosSistema parametros, IHasherClaves hasher, IGeneradorSecretos secretos,
    INotificadorCorreo correo, IOptions<OpcionesSuperAdmin> superAdmin, IOptions<OpcionesSmtp> smtp, TimeProvider reloj, ILogger<CargaInicial> log)
{
    private const long CandadoCarga = 7_301_202_612;

    private sealed record DefinicionModulo(
        string Codigo, string Nombre, string Icono, bool EnMenu, string? Padre, AmbitoModulo Ambito, string Acciones,
        string SuperAdmin, string Administrador, string Tecnico, string Usuario);

    // Acciones: L (leer), E (crear), A (actualizar), D (eliminar). Los padres van antes que sus hijos.
    private static readonly DefinicionModulo[] Modulos =
    [
        new(CodigosModulo.Incidencias, "Incidencias", "incidencia", true, null, AmbitoModulo.General, "LEAD", "LEAD", "LEAD", "LEA", "LEA"),
        new(CodigosModulo.IncidenciasAsignacion, "Asignación de responsables", "responsable", false, CodigosModulo.Incidencias, AmbitoModulo.General, "LA", "LA", "LA", "L", ""),
        new(CodigosModulo.IncidenciasEstados, "Estados de incidencias", "estados", false, CodigosModulo.Incidencias, AmbitoModulo.General, "LA", "LA", "LA", "LA", "L"),
        new(CodigosModulo.Panel, "Panel de indicadores", "grafico", true, null, AmbitoModulo.General, "L", "L", "L", "L", ""),
        new(CodigosModulo.Usuarios, "Usuarios", "usuarios", true, null, AmbitoModulo.Administrativo, "LEAD", "LEAD", "LEAD", "", ""),
        new(CodigosModulo.Auditoria, "Auditoría", "registro", true, null, AmbitoModulo.Administrativo, "L", "L", "L", "", ""),
        new(CodigosModulo.Configuracion, "Configuración", "ajustes", true, null, AmbitoModulo.Superadmin, "L", "L", "", "", ""),
        new(CodigosModulo.ConfiguracionModulos, "Módulos", "modulos", true, CodigosModulo.Configuracion, AmbitoModulo.Superadmin, "LA", "LA", "", "", ""),
        new(CodigosModulo.ConfiguracionRoles, "Roles y plantillas de permisos", "escudo", true, CodigosModulo.Configuracion, AmbitoModulo.Superadmin, "LEAD", "LEAD", "", "", ""),
        new(CodigosModulo.ConfiguracionParametros, "Parámetros del sistema", "controles", true, CodigosModulo.Configuracion, AmbitoModulo.Superadmin, "LA", "LA", "", "", ""),
    ];

    public async Task EjecutarAsync(CancellationToken ct)
    {
        await db.Database.MigrateAsync(ct);
        await auditoria.Database.MigrateAsync(ct);

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        // Si arrancan dos instancias a la vez, la segunda espera y no encuentra nada que insertar.
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({CandadoCarga})", ct);
        var modulos = await CargarModulosAsync(ct);
        var roles = await CargarRolesAsync(ct);
        await CargarPlantillaAsync(modulos, roles, ct);
        await CargarParametrosAsync(ct);
        await db.SaveChangesAsync(ct);
        var notificar = await CrearSuperAdminAsync(roles[CodigosRol.SuperAdmin], ct);
        await transaccion.CommitAsync(ct);
        notificar?.Invoke();
    }

    private async Task<Dictionary<string, Modulo>> CargarModulosAsync(CancellationToken ct)
    {
        var existentes = await db.Modulos.IgnoreQueryFilters().ToListAsync(ct);
        var porCodigo = existentes.GroupBy(m => m.Codigo).ToDictionary(g => g.Key, g => g.OrderBy(m => m.EstaEliminado).First());
        for (var i = 0; i < Modulos.Length; i++)
        {
            var definicion = Modulos[i];
            if (porCodigo.ContainsKey(definicion.Codigo))
                continue;
            var modulo = new Modulo(
                definicion.Codigo, definicion.Nombre, definicion.Icono, definicion.EnMenu, (i + 1) * 10, definicion.Ambito,
                AccionTexto.DeTexto(definicion.Acciones),
                definicion.Padre is null ? null : porCodigo[definicion.Padre].Id);
            db.Add(modulo);
            porCodigo[definicion.Codigo] = modulo;
        }
        return porCodigo;
    }

    private async Task<Dictionary<string, Rol>> CargarRolesAsync(CancellationToken ct)
    {
        Rol[] definiciones =
        [
            new(CodigosRol.SuperAdmin, "Superadministrador", 1, true, AlcanceIncidencias.Todas, esSistema: true),
            new(CodigosRol.Administrador, "Administrador", 10, true, AlcanceIncidencias.Todas, esSistema: true),
            new(CodigosRol.Tecnico, "Técnico", 20, false, AlcanceIncidencias.Todas, esSistema: true),
            new(CodigosRol.Usuario, "Usuario", 30, false, AlcanceIncidencias.Propias, esSistema: true),
        ];
        // Los roles del sistema no se pueden eliminar, así que basta con mirar los vigentes.
        var porCodigo = await db.Roles.ToDictionaryAsync(r => r.Codigo, ct);
        foreach (var rol in definiciones)
        {
            if (porCodigo.TryAdd(rol.Codigo, rol))
                db.Add(rol);
        }
        return porCodigo;
    }

    private async Task CargarPlantillaAsync(Dictionary<string, Modulo> modulos, Dictionary<string, Rol> roles, CancellationToken ct)
    {
        var existentes = (await db.RolModulos.IgnoreQueryFilters().Select(p => new { p.RolId, p.ModuloId }).ToListAsync(ct))
            .Select(p => (p.RolId, p.ModuloId)).ToHashSet();
        foreach (var definicion in Modulos)
        {
            (string Rol, string Acciones)[] permisos =
            [
                (CodigosRol.SuperAdmin, definicion.SuperAdmin),
                (CodigosRol.Administrador, definicion.Administrador),
                (CodigosRol.Tecnico, definicion.Tecnico),
                (CodigosRol.Usuario, definicion.Usuario),
            ];
            var modulo = modulos[definicion.Codigo];
            foreach (var (codigoRol, texto) in permisos)
            {
                var rol = roles[codigoRol];
                // Un permiso vacío también se guarda: distingue "sin acceso" de "todavía no cargado".
                if (!existentes.Contains((rol.Id, modulo.Id)))
                    db.Add(new RolModulo(rol.Id, modulo.Id, AccionTexto.DeTexto(texto)));
            }
        }
    }

    private async Task CargarParametrosAsync(CancellationToken ct)
    {
        Parametro[] definiciones =
        [
            new(ClavesParametro.FallosPorUsuario, "5", TipoParametro.Entero, 3, 50, "Fallos seguidos con un mismo correo antes de suspenderlo."),
            new(ClavesParametro.FallosPorIp, "20", TipoParametro.Entero, 5, 1000, "Fallos desde una misma IP antes de suspenderla."),
            new(ClavesParametro.SuspensionMinutos, "15,30,60,240,1440", TipoParametro.ListaEnteros, 1, 10080, "Minutos de suspensión en cada nivel, separados por comas."),
            new(ClavesParametro.ReinicioNivelDias, "7", TipoParametro.Entero, 1, 90, "Días sin fallos para volver al primer nivel de suspensión."),
            new(ClavesParametro.SolicitudesPorIpHora, "10", TipoParametro.Entero, 1, 1000, "Registros y recuperaciones de clave permitidos por IP en una hora."),
            new(ClavesParametro.TokenAccesoMinutos, "15", TipoParametro.Entero, 5, 60, "Minutos de vigencia del token de acceso."),
            new(ClavesParametro.DuracionDias, "7", TipoParametro.Entero, 1, 30, "Días sin uso tras los que se cierra una sesión."),
            new(ClavesParametro.MaximoPorUsuario, "3", TipoParametro.Entero, 1, 20, "Dispositivos conectados a la vez por usuario."),
            new(ClavesParametro.ClaveTemporalHoras, "24", TipoParametro.Entero, 1, 168, "Horas de vigencia de una contraseña temporal."),
            new(ClavesParametro.CodigoMinutos, "10", TipoParametro.Entero, 5, 60, "Minutos de vigencia del código de recuperación."),
            new(ClavesParametro.CodigoIntentos, "5", TipoParametro.Entero, 1, 10, "Intentos permitidos por código de recuperación."),
        ];
        var existentes = await db.Parametros.Select(p => p.Clave).ToListAsync(ct);
        db.AddRange(definiciones.ExceptBy(existentes, p => p.Clave));
    }

    /// <summary>
    /// Crea el superadministrador si no existe, con una clave aleatoria que solo viaja por correo.
    /// Devuelve el envío, que debe hacerse una vez confirmada la transacción.
    /// </summary>
    private async Task<Action?> CrearSuperAdminAsync(Rol rol, CancellationToken ct)
    {
        if (await db.Usuarios.AnyAsync(u => u.RolId == rol.Id, ct))
            return null;

        var datos = superAdmin.Value;
        if (string.IsNullOrWhiteSpace(datos.Nombre) || string.IsNullOrWhiteSpace(datos.Correo))
        {
            throw new InvalidOperationException(
                "No existe un superadministrador y faltan sus datos: defina SUPERADMIN_NOMBRE y SUPERADMIN_CORREO.");
        }

        var usuario = new Usuario(datos.Nombre, datos.Correo, rol);
        if (await db.Usuarios.AnyAsync(u => u.Correo == usuario.Correo, ct))
            throw new InvalidOperationException("SUPERADMIN_CORREO ya pertenece a un usuario que no es superadministrador.");

        var horas = (await parametros.ObtenerAsync(ct)).ClaveTemporalHoras;
        var clave = secretos.ClaveTemporal();
        usuario.AsignarClaveTemporal(hasher.Hash(clave), reloj.GetUtcNow().UtcDateTime.AddHours(horas));
        db.Add(usuario);
        await db.SaveChangesAsync(ct);

        return () =>
        {
            correo.ClaveTemporal(usuario, clave, esRestablecimiento: false, horas);
            if (smtp.Value.Host.Length == 0)
            {
                log.LogWarning("Se creó el superadministrador, pero sin SMTP_HOST no recibirá su clave. "
                    + "Configure el correo, reinicie y use la recuperación de contraseña.");
            }
            else
            {
                log.LogInformation("Se creó el superadministrador. Su clave temporal se envía a su correo.");
            }
        };
    }
}
