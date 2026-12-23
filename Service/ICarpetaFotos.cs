namespace fotosmigracion.Service;

public enum TipoCarpeta { Pendientes, Procesadas }

/// <summary>Acceso a las carpetas de fotos pendientes y procesadas.</summary>
public interface ICarpetaFotos
{
    bool Existe(TipoCarpeta carpeta);

    /// <summary>Fotos cuya cédula contiene el texto buscado, ordenadas por nombre.</summary>
    IReadOnlyList<FotoArchivo> Listar(TipoCarpeta carpeta, string? buscar);

    /// <summary>Busca una foto por nombre de archivo; null si no existe o el nombre no es válido.</summary>
    FotoArchivo? Buscar(TipoCarpeta carpeta, string? nombre);

    /// <summary>Busca la foto pendiente de una cédula exacta, con cualquiera de las extensiones admitidas.</summary>
    FotoArchivo? BuscarPendiente(string cedula);

    /// <summary>Guarda como pendiente la foto de una cédula; si ya había una, la reemplaza.</summary>
    Task<FotoArchivo> GuardarPendienteAsync(string cedula, byte[] jpeg);
}

/// <param name="Version">Cambia cada vez que se modifica el archivo.</param>
public record FotoArchivo(TipoCarpeta Carpeta, string Nombre, string Cedula, string Ruta, string Version);
