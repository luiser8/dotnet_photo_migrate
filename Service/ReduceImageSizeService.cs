using SkiaSharp;

namespace fotosmigracion.Service;

public class ReduceImageSizeService : IReduceImageSizeService
{
    private const int MaxBytes = 100 * 1024;
    private const int CalidadInicial = 75;
    private const int CalidadMinima = 45;

    // Límites del lado mayor: un recorte chico no pierde detalle y uno enorme no obliga a bajar tanto la calidad.
    private const int LadoMinimo = 600;
    private const int LadoMaximo = 1000;

    public byte[] ReducirParaBaseDeDatos(SKBitmap imagen)
    {
        // Mitad de tamaño y calidad 75, que baja de 10 en 10 hasta entrar en MaxBytes.
        // Si con la calidad mínima no alcanza, se achica más. Achicar nunca agranda la imagen.
        var mitad = Math.Max(imagen.Width, imagen.Height) / 2;
        for (var lado = Math.Clamp(mitad, LadoMinimo, LadoMaximo); ; lado = lado * 3 / 4)
        {
            using var copia = Imagenes.Achicar(imagen, lado);
            for (var calidad = CalidadInicial; calidad >= CalidadMinima; calidad -= 10)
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
