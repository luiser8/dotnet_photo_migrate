namespace fotosmigracion.Service;

public interface IFotoService
{
    Task<ResultadoGuardado> RecortarYGuardarAsync(FotoArchivo foto, Recorte recorte);
}

/// <summary>Recorte en píxeles sobre la imagen ya rotada.</summary>
public record Recorte(int X, int Y, int Ancho, int Alto, int Rotacion);

public record ResultadoGuardado(bool Ok, string Mensaje);
