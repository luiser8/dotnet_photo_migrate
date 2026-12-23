using fotosmigracion.Service;

namespace fotosmigracion.Models;

public record ListaFotosViewModel(
    TipoCarpeta Carpeta, IReadOnlyList<FotoArchivo> Fotos, string? Buscar, int Pagina, int Paginas, int Total, string? Error);

public record EditarFotoViewModel(
    FotoArchivo Foto, string? Buscar, int Posicion, int Total, string? Anterior, string? Siguiente,
    bool? ExisteEnBase, bool TieneFotoEnBase);

public class GuardarFotoRequest
{
    public TipoCarpeta Carpeta { get; set; }
    public string Nombre { get; set; } = "";
    public string Version { get; set; } = "";
    public int X { get; set; }
    public int Y { get; set; }
    public int Ancho { get; set; }
    public int Alto { get; set; }
    public int Rotacion { get; set; }
    public int Luz { get; set; }
    public int Contraste { get; set; }
    public int Color { get; set; }
    public int Nitidez { get; set; }
}
