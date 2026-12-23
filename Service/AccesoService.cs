using System.DirectoryServices.Protocols;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace fotosmigracion.Service;

public class AccesoService : IAccesoService
{
    private const int CredencialesInvalidas = 49;
    private static readonly ResultadoAcceso Rechazado = new(null, "Usuario o contraseña incorrectos.");

    private readonly DominioOptions _dominio;
    private readonly UsuarioGenericoOptions _generico;
    private readonly ILogger<AccesoService> _logger;

    public AccesoService(IOptions<DominioOptions> dominio, IOptions<UsuarioGenericoOptions> generico, ILogger<AccesoService> logger)
    {
        _dominio = dominio.Value;
        _generico = generico.Value;
        _logger = logger;
    }

    public bool UsaDominio => _dominio.Habilitado;

    public string? Dominio => _dominio.Habilitado ? _dominio.Nombre : null;

    public ResultadoAcceso Validar(string usuario, string clave, IPAddress? origen)
    {
        usuario = usuario.Trim();
        // LDAP acepta como anónimo un inicio con clave vacía: nunca debe llegar al dominio.
        if (usuario.Length == 0 || clave.Length == 0)
            return Rechazado;

        return _dominio.Habilitado ? ValidarEnDominio(usuario, clave) : ValidarGenerico(usuario, clave, origen);
    }

    private ResultadoAcceso ValidarGenerico(string usuario, string clave, IPAddress? origen)
    {
        if (_generico.SoloEsteEquipo && (origen is null || !IPAddress.IsLoopback(origen)))
            return new(null, "El usuario genérico solo puede entrar desde el equipo donde corre la aplicación.");

        // Si falta la clave en la configuración, "clave" nunca coincide porque ya se descartó vacía.
        var coincide = usuario.Equals(_generico.Usuario, StringComparison.OrdinalIgnoreCase)
            & CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(clave), Encoding.UTF8.GetBytes(_generico.Clave));
        return coincide ? new(_generico.Usuario, null) : Rechazado;
    }

    private ResultadoAcceso ValidarEnDominio(string usuario, string clave)
    {
        // Se admite "usuario", "DOMINIO\usuario" y "usuario@dominio".
        var cuenta = usuario[(usuario.LastIndexOf('\\') + 1)..].Split('@')[0];
        if (cuenta.Length == 0)
            return Rechazado;

        try
        {
            // Si el controlador acepta la conexión, el usuario y la clave son válidos.
            using var conexion = Conectar(cuenta, clave);
            return new(cuenta, null);
        }
        catch (LdapException ex) when (ex.ErrorCode == CredencialesInvalidas)
        {
            return Rechazado;
        }
        catch (LdapException ex)
        {
            _logger.LogError(ex, "No se pudo consultar el dominio {Dominio}", _dominio.Nombre);
            return new(null, "No se pudo consultar el dominio. Intenta de nuevo o comunicate con IT.");
        }
    }

    private LdapConnection Conectar(string cuenta, string clave)
    {
        var servidor = string.IsNullOrWhiteSpace(_dominio.Servidor) ? _dominio.Nombre : _dominio.Servidor;
        var conexion = new LdapConnection(new LdapDirectoryIdentifier(servidor, _dominio.Ldaps ? 636 : 389))
        {
            Timeout = TimeSpan.FromSeconds(10)
        };
        try
        {
            conexion.SessionOptions.ProtocolVersion = 3;
            conexion.SessionOptions.ReferralChasing = ReferralChasingOptions.None;

            // En ambos casos la clave viaja protegida hasta el controlador.
            if (_dominio.Ldaps)
            {
                conexion.SessionOptions.SecureSocketLayer = true;
                conexion.AuthType = AuthType.Basic;
                conexion.Bind(new NetworkCredential($"{cuenta}@{_dominio.Nombre}", clave));
            }
            else
            {
                if (!OperatingSystem.IsWindows())
                    throw new PlatformNotSupportedException("Fuera de Windows se requiere Dominio:Ldaps = true.");
                conexion.SessionOptions.Signing = true;
                conexion.SessionOptions.Sealing = true;
                conexion.AuthType = AuthType.Negotiate;
                conexion.Bind(new NetworkCredential(cuenta, clave, _dominio.Nombre));
            }
            return conexion;
        }
        catch
        {
            conexion.Dispose();
            throw;
        }
    }
}
