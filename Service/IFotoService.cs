namespace fotosmigracion.Service;

public interface IFotoService
{
    Task<ResultadoGuardado> RecortarYGuardarAsync(FotoArchivo foto, Recorte recorte, Mejora mejora);
}

/// <summary>Recorte en píxeles sobre la imagen ya rotada.</summary>
public record Recorte(int X, int Y, int Ancho, int Alto, int Rotacion);

/// <summary>Ajustes de imagen; en 0 no cambian nada.</summary>
/// <param name="Luz">De -100 a 100. Positivo aclara, negativo oscurece.</param>
/// <param name="Contraste">De -100 a 100.</param>
/// <param name="Color">De -100 (blanco y negro) a 100.</param>
/// <param name="Nitidez">De 0 a 100.</param>
public record Mejora(int Luz, int Contraste, int Color, int Nitidez);

public record ResultadoGuardado(bool Ok, string Mensaje);
