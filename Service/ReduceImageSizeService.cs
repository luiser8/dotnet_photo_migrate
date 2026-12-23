using SkiaSharp;

namespace fotosmigracion.Service;

public class ReduceImageSizeService : IReduceImageSizeService
{
    private const int MaxBytes = 100 * 1024;
    private const int LadoMaximo = 1000;

    public byte[] ReducirParaBaseDeDatos(SKBitmap imagen)
    {
        // Un recorte ya puede ser chico: solo se achica si supera LadoMaximo.
        for (var lado = LadoMaximo; ; lado = lado * 3 / 4)
        {
            using var copia = Imagenes.Achicar(imagen, lado);
            for (var calidad = 85; calidad >= 45; calidad -= 10)
            {
                var bytes = Imagenes.Jpeg(copia, calidad);
                if (bytes.Length <= MaxBytes)
                    return bytes;
            }
        }
    }

    public byte[] CrearMiniatura(string ruta, int lado)
    {
        using var imagen = Imagenes.Cargar(File.ReadAllBytes(ruta), lado);
        using var miniatura = Imagenes.Achicar(imagen, lado);
        return Imagenes.Jpeg(miniatura, 75);
    }
}
