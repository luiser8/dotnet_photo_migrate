using Microsoft.Extensions.Options;

namespace fotosmigracion.Service;

public class CarpetaFotos : ICarpetaFotos
{
    private static readonly string[] Extensiones = [".jpg", ".jpeg"];
    private readonly string _pendientes;
    private readonly string _procesadas;

    public CarpetaFotos(IOptions<FotosOptions> options)
    {
        _pendientes = Path.GetFullPath(options.Value.CarpetaPendientes);
        _procesadas = Path.GetFullPath(options.Value.CarpetaProcesadas);
    }

    public bool Existe(TipoCarpeta carpeta) => Directory.Exists(Ruta(carpeta));

    public IReadOnlyList<FotoArchivo> Listar(TipoCarpeta carpeta, string? buscar)
    {
        buscar = buscar?.Trim() ?? "";
        return new DirectoryInfo(Ruta(carpeta)).EnumerateFiles()
            .Where(f => EsFoto(f.Name))
            .Where(f => Path.GetFileNameWithoutExtension(f.Name).Contains(buscar, StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
            .Select(f => Crear(carpeta, f))
            .ToList();
    }

    public FotoArchivo? Buscar(TipoCarpeta carpeta, string? nombre)
    {
        // El nombre llega del navegador: no puede contener rutas.
        if (string.IsNullOrWhiteSpace(nombre) || nombre.IndexOfAny(['/', '\\', ':']) >= 0 || !EsFoto(nombre))
            return null;

        var archivo = new FileInfo(Path.Combine(Ruta(carpeta), nombre));
        return archivo.Exists ? Crear(carpeta, archivo) : null;
    }

    public FotoArchivo? BuscarPendiente(string cedula) =>
        Listar(TipoCarpeta.Pendientes, cedula).FirstOrDefault(f => f.Cedula.Equals(cedula, StringComparison.OrdinalIgnoreCase));

    public async Task<FotoArchivo> GuardarPendienteAsync(string cedula, byte[] jpeg)
    {
        var nombre = BuscarPendiente(cedula)?.Nombre ?? $"{cedula}.jpg";
        var temporal = Path.Combine(_pendientes, $".{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllBytesAsync(temporal, jpeg);
            File.Move(temporal, Path.Combine(_pendientes, nombre), overwrite: true);
        }
        finally
        {
            File.Delete(temporal);
        }
        return Buscar(TipoCarpeta.Pendientes, nombre) ?? throw new IOException($"No se pudo guardar {nombre}.");
    }

    private string Ruta(TipoCarpeta carpeta) => carpeta == TipoCarpeta.Procesadas ? _procesadas : _pendientes;

    private static bool EsFoto(string nombre) =>
        !nombre.StartsWith('.') && Extensiones.Contains(Path.GetExtension(nombre), StringComparer.OrdinalIgnoreCase);

    private static FotoArchivo Crear(TipoCarpeta carpeta, FileInfo f) => new(
        carpeta,
        f.Name,
        Path.GetFileNameWithoutExtension(f.Name).Trim(),
        f.FullName,
        $"{f.LastWriteTimeUtc.Ticks:x}-{f.Length:x}");
}
