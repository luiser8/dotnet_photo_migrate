using fotosmigracion.Repository;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace fotosmigracion.Service;

public class FotoService : IFotoService
{
    private const int LadoMinimo = 50;

    private readonly IRepositoryPhotos _repositorio;
    private readonly IReduceImageSizeService _reductor;
    private readonly string _procesadas;
    private readonly ILogger<FotoService> _logger;

    public FotoService(IRepositoryPhotos repositorio, IReduceImageSizeService reductor,
        IOptions<FotosOptions> options, ILogger<FotoService> logger)
    {
        _repositorio = repositorio;
        _reductor = reductor;
        _procesadas = Path.GetFullPath(options.Value.CarpetaProcesadas);
        _logger = logger;
    }

    public async Task<ResultadoGuardado> RecortarYGuardarAsync(FotoArchivo foto, Recorte recorte, Mejora mejora)
    {
        if (recorte.Rotacion % 90 != 0)
            return new(false, "La rotación no es válida.");

        // El temporal va en la carpeta de destino para que el reemplazo final sea un simple renombrado.
        var temporal = Path.Combine(_procesadas, $".{Guid.NewGuid():N}.tmp");
        // Una foto ya procesada se reemplaza en su lugar; una pendiente pasa a procesadas.
        var esPendiente = foto.Carpeta == TipoCarpeta.Pendientes;
        var destino = esPendiente ? Path.Combine(_procesadas, $"{foto.Cedula}.jpg") : foto.Ruta;
        try
        {
            Directory.CreateDirectory(_procesadas);

            byte[] paraBase;
            using (var original = Imagenes.Cargar(await File.ReadAllBytesAsync(foto.Ruta)))
            using (var imagen = Imagenes.Rotar(original, ((recorte.Rotacion % 360) + 360) % 360))
            {
                var area = SKRectI.Intersect(
                    SKRectI.Create(recorte.X, recorte.Y, recorte.Ancho, recorte.Alto),
                    SKRectI.Create(imagen.Width, imagen.Height));
                if (area.Width < LadoMinimo || area.Height < LadoMinimo)
                    return new(false, $"El recorte es muy chico (mínimo {LadoMinimo} × {LadoMinimo} píxeles).");

                using var recortada = Imagenes.Recortar(imagen, area);
                using var mejorada = Imagenes.Mejorar(recortada, mejora);
                paraBase = _reductor.ReducirParaBaseDeDatos(mejorada);
                await File.WriteAllBytesAsync(temporal, Imagenes.Jpeg(mejorada, 92));
            }

            // Primero la base: si falla o la cédula no existe, el archivo queda sin cambios.
            var idAl = await _repositorio.UpdateAllFotosRepository(foto.Cedula, paraBase);
            if (idAl <= 0)
                return new(false, $"La cédula {foto.Cedula} no existe en la base de datos. No se guardó nada.");

            try
            {
                File.Move(temporal, destino, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogError(ex, "Base actualizada pero no se pudo escribir {Archivo} en procesadas", foto.Nombre);
                return new(false, "La base de datos se actualizó, pero no se pudo guardar el archivo en la carpeta de procesadas. Vuelve a guardar.");
            }

            try
            {
                if (esPendiente)
                    File.Delete(foto.Ruta);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogError(ex, "Foto procesada pero no se pudo quitar {Archivo} de pendientes", foto.Nombre);
                return new(true, $"Foto de la cédula {foto.Cedula} guardada, pero no se pudo quitar de las pendientes.");
            }

            _logger.LogInformation("Foto {Archivo} guardada para IdAl {IdAl}", foto.Nombre, idAl);
            return new(true, $"Foto de la cédula {foto.Cedula} guardada en la base de datos y en la carpeta de procesadas.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error guardando {Archivo}", foto.Nombre);
            return new(false, "No se pudo guardar la foto. El archivo quedó sin cambios.");
        }
        finally
        {
            try { File.Delete(temporal); }
            catch (Exception ex) { _logger.LogWarning(ex, "No se pudo borrar el temporal {Temporal}", temporal); }
        }
    }
}
