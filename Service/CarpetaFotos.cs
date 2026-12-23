using Microsoft.Extensions.Options;

namespace fotosmigracion.Service;

public class CarpetaFotos : ICarpetaFotos
{
    private static readonly string[] Extensiones = [".jpg", ".jpeg"];
    private readonly string _carpeta;

    public CarpetaFotos(IOptions<FotosOptions> options) => _carpeta = Path.GetFullPath(options.Value.CarpetaPendientes);

    public bool Existe => Directory.Exists(_carpeta);

    public IReadOnlyList<FotoArchivo> Listar(string? buscar)
    {
        buscar = buscar?.Trim() ?? "";
        return new DirectoryInfo(_carpeta).EnumerateFiles()
            .Where(f => EsFoto(f.Name))
            .Where(f => Path.GetFileNameWithoutExtension(f.Name).Contains(buscar, StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
            .Select(Crear)
            .ToList();
    }

    public FotoArchivo? Buscar(string? nombre)
    {
        // El nombre llega del navegador: no puede contener rutas.
        if (string.IsNullOrWhiteSpace(nombre) || nombre.IndexOfAny(['/', '\\', ':']) >= 0 || !EsFoto(nombre))
            return null;

        var archivo = new FileInfo(Path.Combine(_carpeta, nombre));
        return archivo.Exists ? Crear(archivo) : null;
    }

    public FotoArchivo? BuscarPorCedula(string cedula) =>
        Listar(cedula).FirstOrDefault(f => f.Cedula.Equals(cedula, StringComparison.OrdinalIgnoreCase));

    public async Task<FotoArchivo> GuardarAsync(string cedula, byte[] jpeg)
    {
        var nombre = BuscarPorCedula(cedula)?.Nombre ?? $"{cedula}.jpg";
        var temporal = Path.Combine(_carpeta, $".{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllBytesAsync(temporal, jpeg);
            File.Move(temporal, Path.Combine(_carpeta, nombre), overwrite: true);
        }
        finally
        {
            File.Delete(temporal);
        }
        return Buscar(nombre) ?? throw new IOException($"No se pudo guardar {nombre}.");
    }

    private static bool EsFoto(string nombre) =>
        !nombre.StartsWith('.') && Extensiones.Contains(Path.GetExtension(nombre), StringComparer.OrdinalIgnoreCase);

    private static FotoArchivo Crear(FileInfo f) => new(
        f.Name,
        Path.GetFileNameWithoutExtension(f.Name).Trim(),
        f.FullName,
        $"{f.LastWriteTimeUtc.Ticks:x}-{f.Length:x}");
}
