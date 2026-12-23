using System.Net;

namespace fotosmigracion.Service;

public interface IAccesoService
{
    bool UsaDominio { get; }

    /// <summary>Dominio con el que se entra, o null si el ingreso por dominio está desactivado.</summary>
    string? Dominio { get; }

    /// <param name="origen">Dirección desde la que se conecta el usuario.</param>
    ResultadoAcceso Validar(string usuario, string clave, IPAddress? origen);
}

/// <param name="Usuario">Nombre de quien entró, o null si no se permitió.</param>
public record ResultadoAcceso(string? Usuario, string? Error);
