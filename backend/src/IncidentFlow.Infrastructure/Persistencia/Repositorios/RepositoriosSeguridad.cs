using IncidentFlow.Application.Comun;
using IncidentFlow.Application.Configuracion;
using IncidentFlow.Application.Seguridad;
using IncidentFlow.Application.Usuarios;
using IncidentFlow.Domain.Configuracion;
using IncidentFlow.Domain.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace IncidentFlow.Infrastructure.Persistencia.Repositorios;

internal static class Busqueda
{
    /// <summary>Patrón ILIKE "contiene", con los comodines del usuario escapados con "\".</summary>
    public static string Contiene(string texto) =>
        $"%{texto.Trim().Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_")}%";
}

internal sealed class RepositorioUsuarios(IncidentFlowDbContext db) : IRepositorioUsuarios
{
    public void Agregar(Usuario usuario) => db.Add(usuario);
    public void Agregar(UsuarioModulo restriccion) => db.Add(restriccion);

    public Task<Usuario?> ObtenerAsync(Guid id, CancellationToken ct = default) =>
        db.Usuarios.Include(u => u.Rol).Include(u => u.Restricciones).FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<Usuario?> PorCorreoAsync(string correo, CancellationToken ct = default) =>
        db.Usuarios.Include(u => u.Rol).FirstOrDefaultAsync(u => u.Correo == correo, ct);

    public Task<bool> ExisteCorreoAsync(string correo, Guid? excepto, CancellationToken ct = default) =>
        db.Usuarios.AnyAsync(u => u.Correo == correo && u.Id != excepto, ct);

    public async Task<Pagina<Usuario>> ListarAsync(FiltroUsuarios filtro, int nivelMinimo, CancellationToken ct = default)
    {
        var consulta = db.Usuarios.AsNoTracking().Include(u => u.Rol).Where(u => u.Rol.Nivel > nivelMinimo);
        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var patron = Busqueda.Contiene(filtro.Texto);
            consulta = consulta.Where(u => EF.Functions.ILike(u.Nombre, patron, @"\") || EF.Functions.ILike(u.Correo, patron, @"\"));
        }
        if (filtro.RolId is { } rolId)
            consulta = consulta.Where(u => u.RolId == rolId);
        if (filtro.Activo is { } activo)
            consulta = consulta.Where(u => u.Activo == activo);

        var total = await consulta.LongCountAsync(ct);
        var elementos = await consulta.OrderBy(u => u.Nombre).ThenBy(u => u.Id)
            .Skip(filtro.Paginacion.Desplazamiento).Take(filtro.Paginacion.Tamano).ToListAsync(ct);
        return new(elementos, filtro.Paginacion.Numero, filtro.Paginacion.Tamano, total);
    }

    public Task<int> OtrosSuperAdminsActivosAsync(Guid excepto, CancellationToken ct = default) =>
        db.Usuarios.CountAsync(u => u.Id != excepto && u.Activo && u.Rol.Codigo == CodigosRol.SuperAdmin, ct);

    public Task<List<Usuario>> ResponsablesAsync(CancellationToken ct = default) =>
        db.Usuarios.AsNoTracking()
            .Where(u => u.Activo && (u.Rol.Codigo == CodigosRol.Tecnico || u.Rol.Codigo == CodigosRol.Administrador))
            .OrderBy(u => u.Nombre).ToListAsync(ct);
}

internal sealed class RepositorioRoles(IncidentFlowDbContext db) : IRepositorioRoles
{
    public void Agregar(Rol rol) => db.Add(rol);
    public void Agregar(RolModulo permiso) => db.Add(permiso);

    public Task<List<Rol>> ListarAsync(CancellationToken ct = default) =>
        db.Roles.AsNoTracking().OrderBy(r => r.Nivel).ThenBy(r => r.Nombre).ToListAsync(ct);

    public Task<Rol?> ObtenerAsync(Guid id, CancellationToken ct = default) =>
        db.Roles.Include(r => r.Permisos).ThenInclude(p => p.Modulo).FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<Rol?> PorCodigoAsync(string codigo, CancellationToken ct = default) =>
        db.Roles.FirstOrDefaultAsync(r => r.Codigo == codigo, ct);

    public Task<bool> TieneUsuariosAsync(Guid rolId, CancellationToken ct = default) =>
        db.Usuarios.AnyAsync(u => u.RolId == rolId, ct);

    public Task<List<Modulo>> ModulosAsync(CancellationToken ct = default) =>
        db.Modulos.OrderBy(m => m.Posicion).ThenBy(m => m.Codigo).ToListAsync(ct);
}

internal sealed class RepositorioSesiones(IncidentFlowDbContext db) : IRepositorioSesiones
{
    public void Agregar(Sesion sesion) => db.Add(sesion);
    public void Agregar(TokenRefresco token) => db.Add(token);

    public Task<List<Sesion>> ActivasAsync(Guid usuarioId, DateTime ahora, CancellationToken ct = default) =>
        db.Sesiones.Where(s => s.UsuarioId == usuarioId && s.RevocadaEn == null && s.ExpiraEn > ahora).ToListAsync(ct);

    public Task<Sesion?> ObtenerAsync(Guid id, CancellationToken ct = default) =>
        db.Sesiones.FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<TokenRefresco?> BuscarTokenAsync(string hash, CancellationToken ct = default) =>
        db.TokensRefresco.IgnoreQueryFilters()
            .Include(t => t.Sesion).ThenInclude(s => s.Usuario).ThenInclude(u => u.Rol)
            .FirstOrDefaultAsync(t => t.HashToken == hash, ct);

    public async Task<bool> MarcarUsadoAsync(Guid tokenId, Guid reemplazadoPorId, DateTime ahora, CancellationToken ct = default) =>
        await db.TokensRefresco.Where(t => t.Id == tokenId && t.UsadoEn == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.UsadoEn, ahora)
                .SetProperty(t => t.ReemplazadoPorId, reemplazadoPorId), ct) == 1;
}

internal sealed class RepositorioRecuperaciones(IncidentFlowDbContext db) : IRepositorioRecuperaciones
{
    public void Agregar(RecuperacionClave recuperacion) => db.Add(recuperacion);

    public Task<RecuperacionClave?> ObtenerAsync(Guid id, CancellationToken ct = default) =>
        db.RecuperacionesClave.Include(r => r.Usuario).ThenInclude(u => u.Rol).FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<List<RecuperacionClave>> RecientesAsync(Guid usuarioId, DateTime desde, CancellationToken ct = default) =>
        db.RecuperacionesClave.Where(r => r.UsuarioId == usuarioId && r.FechaCreacion >= desde).ToListAsync(ct);

    public async Task<bool> ConsumirIntentoAsync(Guid id, int maximo, DateTime ahora, CancellationToken ct = default) =>
        await db.RecuperacionesClave
            .Where(r => r.Id == id && r.UsadaEn == null && r.AnuladaEn == null && r.ExpiraEn > ahora && r.Intentos < maximo)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Intentos, r => r.Intentos + 1), ct) == 1;

    public async Task<bool> MarcarUsadaAsync(Guid id, DateTime ahora, CancellationToken ct = default) =>
        await db.RecuperacionesClave.Where(r => r.Id == id && r.UsadaEn == null)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.UsadaEn, ahora), ct) == 1;
}

internal sealed class RepositorioParametros(IncidentFlowDbContext db) : IRepositorioParametros
{
    public Task<List<Parametro>> ListarAsync(CancellationToken ct = default) =>
        db.Parametros.AsNoTracking().OrderBy(p => p.Clave).ToListAsync(ct);

    public Task<Parametro?> ObtenerAsync(string clave, CancellationToken ct = default) =>
        db.Parametros.FirstOrDefaultAsync(p => p.Clave == clave, ct);
}
