using System.Buffers.Text;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using IncidentFlow.Application.Seguridad;
using IncidentFlow.Domain.Seguridad;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace IncidentFlow.Infrastructure.Seguridad;

public sealed class OpcionesJwt
{
    public const string Seccion = "Jwt";
    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;

    public SymmetricSecurityKey Llave() => new(Encoding.UTF8.GetBytes(Secret));
}

public sealed class OpcionesRecuperacion
{
    public const string Seccion = "Recuperacion";
    public string Secret { get; set; } = string.Empty;
}

/// <summary>El token solo identifica al usuario y su sesión: los permisos se leen siempre de la base.</summary>
internal sealed class EmisorTokenAcceso(IOptions<OpcionesJwt> opciones, TimeProvider reloj) : IEmisorTokenAcceso
{
    private readonly JsonWebTokenHandler _manejador = new();

    public string Emitir(Usuario usuario, Guid sesionId, DateTime expira)
    {
        var jwt = opciones.Value;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        return _manejador.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            IssuedAt = ahora,
            NotBefore = ahora,
            Expires = expira,
            Subject = new ClaimsIdentity(
            [
                new Claim(Reclamos.Usuario, usuario.Id.ToString()),
                new Claim(Reclamos.Sesion, sesionId.ToString()),
                new Claim(Reclamos.Correo, usuario.Correo),
            ]),
            SigningCredentials = new SigningCredentials(jwt.Llave(), SecurityAlgorithms.HmacSha256),
        });
    }
}

internal sealed class GeneradorSecretos(IOptions<OpcionesRecuperacion> opciones) : IGeneradorSecretos
{
    /// <summary>Sin caracteres que se confundan al copiarlos (0/O, 1/l/I).</summary>
    private const string Alfabeto = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz23456789";

    public string ClaveTemporal() => RandomNumberGenerator.GetString(Alfabeto, 14);

    public string CodigoRecuperacion() => RandomNumberGenerator.GetString("0123456789", 6);

    /// <summary>HMAC y no un hash simple: con solo un millón de códigos, sin la llave se probarían todos.</summary>
    public string HashCodigo(Guid solicitudId, string codigo) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(opciones.Value.Secret), Encoding.UTF8.GetBytes($"{solicitudId:N}:{codigo}")));

    public bool CodigoCorrecto(Guid solicitudId, string? codigo, string hashGuardado)
    {
        var limpio = codigo?.Trim();
        return limpio is { Length: 6 } && CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(HashCodigo(solicitudId, limpio)), Encoding.ASCII.GetBytes(hashGuardado));
    }

    public string TokenRefresco() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    public string HashToken(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
