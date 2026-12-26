using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using IncidentFlow.Application.Seguridad;
using NSec.Cryptography;

namespace IncidentFlow.Infrastructure.Seguridad;

/// <summary>
/// Argon2id con los parámetros mínimos de OWASP. Formato guardado:
/// $argon2id$v=19$m=19456,t=2,p=1$sal$hash. La verificación usa los parámetros del propio texto,
/// así que se pueden subir sin invalidar las claves existentes.
/// </summary>
internal sealed class HasherArgon2 : IHasherClaves
{
    private const int MemoriaKiB = 19_456;
    private const int Pasadas = 2;
    private const int BytesSal = 16;
    private const int BytesHash = 32;

    private readonly Lazy<string> _hashSeñuelo;

    public HasherArgon2() => _hashSeñuelo = new(() => Hash("no-corresponde-a-ninguna-cuenta"));

    public string Hash(string clave)
    {
        var sal = RandomNumberGenerator.GetBytes(BytesSal);
        var hash = Derivar(clave, sal, MemoriaKiB, Pasadas, BytesHash);
        return $"$argon2id$v=19$m={MemoriaKiB},t={Pasadas},p=1${Codificar(sal)}${Codificar(hash)}";
    }

    public bool Verificar(string clave, string hashGuardado)
    {
        var partes = hashGuardado.Split('$');
        if (partes is not ["", "argon2id", "v=19", var parametros, var sal64, var hash64])
            return false;
        if (parametros.Split(',') is not [['m', '=', .. var m], ['t', '=', .. var t], "p=1"]
            || !int.TryParse(m, NumberStyles.None, CultureInfo.InvariantCulture, out var memoria)
            || !int.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out var pasadas))
        {
            return false;
        }

        var esperado = Decodificar(hash64);
        return CryptographicOperations.FixedTimeEquals(
            Derivar(clave, Decodificar(sal64), memoria, pasadas, esperado.Length), esperado);
    }

    public void SimularVerificacion(string clave) => Verificar(clave, _hashSeñuelo.Value);

    private static byte[] Derivar(string clave, byte[] sal, int memoria, int pasadas, int longitud) =>
        PasswordBasedKeyDerivationAlgorithm
            .Argon2id(new Argon2Parameters { DegreeOfParallelism = 1, MemorySize = memoria, NumberOfPasses = pasadas })
            .DeriveBytes(Encoding.UTF8.GetBytes(clave), sal, longitud);

    private static string Codificar(byte[] datos) => Convert.ToBase64String(datos).TrimEnd('=');

    private static byte[] Decodificar(string texto) =>
        Convert.FromBase64String(texto.PadRight(texto.Length + (4 - texto.Length % 4) % 4, '='));
}
