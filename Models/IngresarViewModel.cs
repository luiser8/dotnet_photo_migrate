namespace fotosmigracion.Models;

public class IngresarViewModel
{
    public string? Usuario { get; set; }
    public string? Clave { get; set; }
    public string? ReturnUrl { get; set; }
    public string? Error { get; set; }

    /// <summary>Dominio con el que se entra; null en modo administrador.</summary>
    public string? Dominio { get; set; }
}
