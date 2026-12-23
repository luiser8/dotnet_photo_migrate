using SkiaSharp;

namespace fotosmigracion.Service;

public interface IReduceImageSizeService
{
    /// <summary>Devuelve la imagen como JPEG de 100 KB o menos, para guardar en la base.</summary>
    byte[] ReducirParaBaseDeDatos(SKBitmap imagen);

    /// <summary>Devuelve una miniatura JPEG del archivo.</summary>
    byte[] CrearMiniatura(string ruta, int lado);
}
