namespace fotosmigracion.Service;

public class FotosOptions
{
    /// <summary>Fotos por procesar; el nombre de cada archivo es la cédula.</summary>
    public string CarpetaPendientes { get; set; } = "";

    /// <summary>Destino de las fotos ya guardadas en la base.</summary>
    public string CarpetaProcesadas { get; set; } = "";
    public int PorPagina { get; set; } = 48;

    /// <summary>Al procesar se borra el pendiente: si fueran la misma carpeta se perdería la foto.</summary>
    public bool CarpetasDistintas => !Normalizar(CarpetaPendientes).Equals(
        Normalizar(CarpetaProcesadas), StringComparison.OrdinalIgnoreCase);

    private static string Normalizar(string ruta) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(ruta));
}
