namespace fotosmigracion.Models;

public class IngresarViewModel
{
    public string? Usuario { get; set; }
    public string? Clave { get; set; }
    public string? ReturnUrl { get; set; }
    public string? Error { get; set; }
    public bool UsaDominio { get; set; }
}
