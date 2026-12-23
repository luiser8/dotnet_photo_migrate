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

    /// <summary>Aplica los ajustes de imagen.</summary>
    /// <remarks>wwwroot/js/editor.js hace las mismas cuentas para la vista previa: si cambian aquí, cambian allá.</remarks>
    public static SKBitmap Mejorar(SKBitmap imagen, Mejora mejora)
    {
        var luz = Math.Clamp(mejora.Luz, -100, 100);
        var contraste = Math.Clamp(mejora.Contraste, -100, 100);
        var color = Math.Clamp(mejora.Color, -100, 100);
        var nitidez = Math.Clamp(mejora.Nitidez, 0, 100);

        // Luz: curva gamma, que aclara los tonos medios sin quemar los blancos. Contraste: alrededor del gris medio.
        var tabla = new byte[256];
        for (var i = 0; i < tabla.Length; i++)
        {
            var v = Math.Pow(i / 255.0, Math.Pow(2, -luz / 100.0));
            v = (v - 0.5) * (1 + contraste / 200.0) + 0.5;
            tabla[i] = (byte)Math.Round(Math.Clamp(v, 0, 1) * 255);
        }

        var s = 1 + color / 100f;
        const float r = 0.213f, g = 0.715f, b = 0.072f;
        float[] saturacion =
        [
            r + (1 - r) * s, g - g * s, b - b * s, 0, 0,
            r - r * s, g + (1 - g) * s, b - b * s, 0, 0,
            r - r * s, g - g * s, b + (1 - b) * s, 0, 0,
            0, 0, 0, 1, 0
        ];

        var sinCambio = Enumerable.Range(0, 256).Select(i => (byte)i).ToArray();
        using var porTabla = SKColorFilter.CreateTable(sinCambio, tabla, tabla, tabla);
        using var porMatriz = SKColorFilter.CreateColorMatrix(saturacion);
        using var tonos = SKColorFilter.CreateCompose(porMatriz, porTabla);
        using var ajustada = SKImageFilter.CreateColorFilter(tonos);

        // Nitidez: se resta una copia desenfocada. El radio depende del tamaño para que se note igual en cualquier foto.
        var sigma = 0.002f * Math.Max(imagen.Width, imagen.Height);
        var fuerza = nitidez * 1.5f / 100;
        using var desenfocada = SKImageFilter.CreateBlur(sigma, sigma, SKShaderTileMode.Clamp, ajustada);
        using var nitida = SKImageFilter.CreateArithmetic(0, 1 + fuerza, -fuerza, 0, true, desenfocada, ajustada);

        var destino = new SKBitmap(imagen.Info);
        using var canvas = new SKCanvas(destino);
        using var pintura = new SKPaint { ImageFilter = nitidez > 0 ? nitida : ajustada };
        canvas.DrawBitmap(imagen, 0, 0, SKSamplingOptions.Default, pintura);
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
