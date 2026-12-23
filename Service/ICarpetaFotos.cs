namespace fotosmigracion.Service;

/// <summary>Carpeta de fotos pendientes de procesar.</summary>
public interface ICarpetaFotos
{
    bool Existe { get; }

    /// <summary>Fotos cuya cédula contiene el texto buscado, ordenadas por nombre.</summary>
    IReadOnlyList<FotoArchivo> Listar(string? buscar);

    /// <summary>Busca una foto por nombre de archivo; null si no existe o el nombre no es válido.</summary>
    FotoArchivo? Buscar(string? nombre);

    /// <summary>Busca la foto de una cédula exacta, con cualquiera de las extensiones admitidas.</summary>
    FotoArchivo? BuscarPorCedula(string cedula);

    /// <summary>Guarda la foto de una cédula; si ya había una, la reemplaza.</summary>
    Task<FotoArchivo> GuardarAsync(string cedula, byte[] jpeg);
}

/// <param name="Version">Cambia cada vez que se modifica el archivo.</param>
public record FotoArchivo(string Nombre, string Cedula, string Ruta, string Version);
