using System.Net;

namespace fotosmigracion.Service;

public interface IAccesoService
{
    bool UsaDominio { get; }

    /// <param name="origen">Dirección desde la que se conecta el usuario.</param>
    ResultadoAcceso Validar(string usuario, string clave, IPAddress? origen);
}

/// <param name="Usuario">Nombre de quien entró, o null si no se permitió.</param>
public record ResultadoAcceso(string? Usuario, string? Error);
