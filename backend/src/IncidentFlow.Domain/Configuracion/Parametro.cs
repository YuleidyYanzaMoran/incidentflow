using System.Globalization;
using IncidentFlow.Domain.Comun;
using IncidentFlow.Domain.Excepciones;

namespace IncidentFlow.Domain.Configuracion;

public enum TipoParametro
{
    Entero,
    ListaEnteros,
}

/// <summary>Ajuste del sistema que el superadministrador edita desde el panel.</summary>
public class Parametro : EntidadEliminable
{
    private Parametro() { }

    public Parametro(string clave, string valor, TipoParametro tipo, int minimo, int maximo, string descripcion)
    {
        Clave = clave;
        Tipo = tipo;
        Minimo = minimo;
        Maximo = maximo;
        Descripcion = descripcion;
        Valor = Normalizar(valor);
    }

    public string Clave { get; private set; } = null!;
    public string Valor { get; private set; } = null!;
    public TipoParametro Tipo { get; private set; }
    public int Minimo { get; private set; }
    public int Maximo { get; private set; }
    public string Descripcion { get; private set; } = null!;
    public Guid? ActualizadoPor { get; private set; }

    public void CambiarValor(string? valor, Guid usuarioId)
    {
        Valor = Normalizar(valor);
        ActualizadoPor = usuarioId;
    }

    public int[] ComoEnteros() =>
        [.. Valor.Split(',').Select(v => int.Parse(v, CultureInfo.InvariantCulture))];

    private string Normalizar(string? valor)
    {
        var partes = (valor ?? string.Empty).Split(',', StringSplitOptions.TrimEntries);
        if (Tipo == TipoParametro.Entero && partes.Length != 1 || partes.Length > 10)
            throw new ValidacionException($"El valor de '{Clave}' no tiene el formato esperado.");

        var numeros = new List<int>(partes.Length);
        foreach (var parte in partes)
        {
            if (!int.TryParse(parte, NumberStyles.None, CultureInfo.InvariantCulture, out var numero) || numero < Minimo || numero > Maximo)
                throw new ValidacionException($"'{Clave}' solo admite números enteros entre {Minimo} y {Maximo}.");
            numeros.Add(numero);
        }
        return string.Join(',', numeros);
    }
}

public static class ClavesParametro
{
    public const string FallosPorUsuario = "acceso.fallos_por_usuario";
    public const string FallosPorIp = "acceso.fallos_por_ip";
    public const string SuspensionMinutos = "acceso.suspension_minutos";
    public const string ReinicioNivelDias = "acceso.reinicio_nivel_dias";
    public const string SolicitudesPorIpHora = "acceso.solicitudes_por_ip_hora";
    public const string TokenAccesoMinutos = "sesion.token_acceso_minutos";
    public const string DuracionDias = "sesion.duracion_dias";
    public const string MaximoPorUsuario = "sesion.maximo_por_usuario";
    public const string ClaveTemporalHoras = "clave.temporal_horas";
    public const string CodigoMinutos = "recuperacion.codigo_minutos";
    public const string CodigoIntentos = "recuperacion.codigo_intentos";
}
