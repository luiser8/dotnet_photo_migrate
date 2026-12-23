using SkiaSharp;

namespace fotosmigracion.Service;

/// <summary>Operaciones básicas de imagen. Quien llama libera los bitmaps devueltos.</summary>
public static class Imagenes
{
    /// <summary>Decodifica la imagen y aplica la orientación EXIF.</summary>
    /// <param name="ladoMinimo">Si se indica, puede decodificar más chico (y más rápido) sin bajar de ese lado.</param>
    /// <exception cref="InvalidDataException">El contenido no es una imagen válida.</exception>
    public static SKBitmap Cargar(byte[] contenido, int? ladoMinimo = null)
    {
        using var datos = SKData.CreateCopy(contenido);
        using var codec = SKCodec.Create(datos) ?? throw new InvalidDataException("El archivo no es una imagen válida.");

        var tamano = codec.Info.Size;
        if (ladoMinimo is int lado)
        {
            var escala = Math.Min(1f, lado / (float)Math.Max(tamano.Width, tamano.Height));
            var reducido = codec.GetScaledDimensions(escala);
            if (Math.Max(reducido.Width, reducido.Height) >= lado)
                tamano = reducido;
        }

        using var srgb = SKColorSpace.CreateSrgb();
        var original = new SKBitmap(new SKImageInfo(tamano.Width, tamano.Height, SKColorType.Rgba8888, SKAlphaType.Premul, srgb));
        if (codec.GetPixels(original.Info, original.GetPixels()) != SKCodecResult.Success)
        {
            original.Dispose();
            throw new InvalidDataException("La imagen está dañada o incompleta.");
        }

        if (codec.EncodedOrigin is SKEncodedOrigin.TopLeft)
            return original;
        using (original)
            return Orientar(original, codec.EncodedOrigin);
    }

    /// <param name="grados">0, 90, 180 o 270, en sentido horario.</param>
    public static SKBitmap Rotar(SKBitmap imagen, int grados) => Orientar(imagen, grados switch
    {
        0 => SKEncodedOrigin.TopLeft,
        90 => SKEncodedOrigin.RightTop,
        180 => SKEncodedOrigin.BottomRight,
        270 => SKEncodedOrigin.LeftBottom,
        _ => throw new ArgumentOutOfRangeException(nameof(grados))
    });

    public static SKBitmap Recortar(SKBitmap imagen, SKRectI area)
    {
        var destino = new SKBitmap(imagen.Info.WithSize(area.Width, area.Height));
        using var canvas = new SKCanvas(destino);
        canvas.DrawBitmap(imagen, -area.Left, -area.Top, SKSamplingOptions.Default);
        return destino;
    }

    public static SKBitmap Achicar(SKBitmap imagen, int lado)
    {
        var escala = Math.Min(1f, lado / (float)Math.Max(imagen.Width, imagen.Height));
        var info = imagen.Info.WithSize(
            Math.Max(1, (int)Math.Round(imagen.Width * escala)),
            Math.Max(1, (int)Math.Round(imagen.Height * escala)));
        return imagen.Resize(info, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
            ?? throw new InvalidOperationException("No se pudo cambiar el tamaño de la imagen.");
    }

    public static byte[] Jpeg(SKBitmap imagen, int calidad)
    {
        using var datos = imagen.Encode(SKEncodedImageFormat.Jpeg, calidad)
            ?? throw new InvalidOperationException("No se pudo generar el JPEG.");
        return datos.ToArray();
    }

    private static SKBitmap Orientar(SKBitmap imagen, SKEncodedOrigin origen)
    {
        float w = imagen.Width, h = imagen.Height;
        var matriz = origen switch
        {
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),
            SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1),
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1),
            _ => SKMatrix.Identity
        };
        var intercambia = origen is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;

        var destino = new SKBitmap(intercambia
            ? imagen.Info.WithSize(imagen.Height, imagen.Width)
            : imagen.Info);
        using var canvas = new SKCanvas(destino);
        canvas.SetMatrix(matriz);
        canvas.DrawBitmap(imagen, 0, 0, SKSamplingOptions.Default);
        return destino;
    }
}
