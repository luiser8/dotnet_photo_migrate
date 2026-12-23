using System.Collections;
using System.Data;

namespace fotosmigracion.Db;

public interface IDataTableExecute
{
    /// <summary>true si la última ejecución terminó sin errores.</summary>
    bool ErrorStatus { get; }
    string? ErrorMsg { get; }

    Task<DataTable> ExecuteAsync(string name, Hashtable hashtable);
}
