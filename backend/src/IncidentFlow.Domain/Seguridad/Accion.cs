namespace IncidentFlow.Domain.Seguridad;

/// <summary>Acciones que un permiso puede otorgar sobre un módulo.</summary>
[Flags]
public enum Accion
{
    Ninguna = 0,
    Lectura = 1,
    Escritura = 2,
    Actualizacion = 4,
    Eliminacion = 8,
    Todas = Lectura | Escritura | Actualizacion | Eliminacion,
}

/// <summary>Representación compacta de las acciones: L (leer), E (crear), A (actualizar), D (eliminar).</summary>
public static class AccionTexto
{
    private static readonly (char Letra, Accion Accion)[] Letras =
    [
        ('L', Accion.Lectura), ('E', Accion.Escritura), ('A', Accion.Actualizacion), ('D', Accion.Eliminacion),
    ];

    public static string ATexto(this Accion acciones) =>
        string.Concat(Letras.Where(l => acciones.HasFlag(l.Accion)).Select(l => l.Letra));

    public static Accion DeTexto(string texto) =>
        Letras.Where(l => texto.Contains(l.Letra)).Aggregate(Accion.Ninguna, (total, l) => total | l.Accion);
}
