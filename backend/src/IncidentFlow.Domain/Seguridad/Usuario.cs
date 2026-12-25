using System.Net.Mail;
using IncidentFlow.Domain.Comun;
using IncidentFlow.Domain.Excepciones;

namespace IncidentFlow.Domain.Seguridad;

public class Usuario : EntidadEliminable
{
    private Usuario() { }

    public Usuario(string? nombre, string? correo, Rol rol)
    {
        ActualizarDatos(nombre, correo);
        CambiarRol(rol);
    }

    public string Nombre { get; private set; } = null!;

    /// <summary>Correo en minúsculas: es también el nombre de usuario para iniciar sesión.</summary>
    public string Correo { get; private set; } = null!;

    public string HashContrasena { get; private set; } = null!;
    public Guid RolId { get; private set; }
    public Rol Rol { get; private set; } = null!;
    public bool Activo { get; private set; } = true;
    public bool DebeCambiarClave { get; private set; }
    public DateTime? ClaveTemporalExpira { get; private set; }

    public ICollection<UsuarioModulo> Restricciones { get; } = [];

    public void ActualizarDatos(string? nombre, string? correo)
    {
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Trim().Length > 150)
            throw new ValidacionException("El nombre es obligatorio y admite hasta 150 caracteres.");
        Correo = NormalizarCorreo(correo) ?? throw new ValidacionException("El correo electrónico no es válido.");
        Nombre = nombre.Trim();
    }

    public void CambiarRol(Rol rol)
    {
        Rol = rol;
        RolId = rol.Id;
    }

    public void EstablecerActivo(bool activo) => Activo = activo;

    public void AsignarClaveTemporal(string hash, DateTime expira)
    {
        HashContrasena = hash;
        DebeCambiarClave = true;
        ClaveTemporalExpira = expira;
    }

    /// <summary>Clave inicial del superusuario: debe cambiarla, pero no caduca para no perder el acceso.</summary>
    public void AsignarClaveInicial(string hash)
    {
        HashContrasena = hash;
        DebeCambiarClave = true;
        ClaveTemporalExpira = null;
    }

    public void CambiarClave(string hash)
    {
        HashContrasena = hash;
        DebeCambiarClave = false;
        ClaveTemporalExpira = null;
    }

    public bool ClaveTemporalVencida(DateTime ahora) =>
        DebeCambiarClave && ClaveTemporalExpira is { } expira && expira <= ahora;

    /// <summary>Correo sin espacios y en minúsculas, o null si no tiene un formato válido.</summary>
    public static string? NormalizarCorreo(string? correo)
    {
        var valor = correo?.Trim().ToLowerInvariant();
        return !string.IsNullOrEmpty(valor) && valor.Length <= 254
            && MailAddress.TryCreate(valor, out var direccion) && direccion.Address == valor
            ? valor
            : null;
    }
}

public static class PoliticaClave
{
    public const int LongitudMinima = 8;
    public const int LongitudMaxima = 128;

    public static void Validar(string? clave)
    {
        if (clave is null || clave.Length is < LongitudMinima or > LongitudMaxima
            || !clave.Any(char.IsUpper) || !clave.Any(char.IsLower) || !clave.Any(char.IsDigit))
        {
            throw new ValidacionException(
                $"La contraseña debe tener entre {LongitudMinima} y {LongitudMaxima} caracteres, con mayúsculas, minúsculas y números.",
                "CLAVE_DEBIL");
        }
    }
}
