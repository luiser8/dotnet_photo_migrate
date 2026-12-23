namespace fotosmigracion.Service;

public class DominioOptions
{
    public bool Habilitado { get; set; }

    /// <summary>Nombre DNS del dominio, por ejemplo "empresa.local".</summary>
    public string Nombre { get; set; } = "";

    /// <summary>Controlador de dominio. Vacío: se usa el nombre del dominio.</summary>
    public string Servidor { get; set; } = "";

    /// <summary>true: LDAPS (puerto 636). false: LDAP firmado y cifrado con Negotiate, solo en Windows.</summary>
    public bool Ldaps { get; set; }
}

/// <summary>Usuario genérico: solo se usa cuando el ingreso por dominio está desactivado.</summary>
public class UsuarioGenericoOptions
{
    public string Usuario { get; set; } = "";
    public string Clave { get; set; } = "";

    /// <summary>true: solo puede entrar desde el mismo equipo donde corre la aplicación.</summary>
    public bool SoloEsteEquipo { get; set; } = true;
}
