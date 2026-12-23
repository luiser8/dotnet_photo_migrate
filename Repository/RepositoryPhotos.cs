using fotosmigracion.Db;
using Microsoft.Data.SqlClient;
using System.Collections;
using System.Data;

namespace fotosmigracion.Repository;

public class RepositoryPhotos : IRepositoryPhotos
{
    private readonly IDataTableExecute _dbCon;
    private readonly IConnectionFactory _connectionFactory;

    public RepositoryPhotos(IDataTableExecute dataTableExecute, IConnectionFactory connectionFactory)
    {
        _dbCon = dataTableExecute;
        _connectionFactory = connectionFactory;
    }

    public async Task<int> UpdateAllFotosRepository(string cedula, byte[] newFoto)
    {
        var parametros = new Hashtable
        {
            ["@Cedula"] = cedula,
            ["@NewFoto"] = newFoto
        };

        var dt = await _dbCon.ExecuteAsync("SP_Update_newFotos", parametros);

        if (!_dbCon.ErrorStatus)
            throw new InvalidOperationException(_dbCon.ErrorMsg);

        // El SP captura sus errores y los devuelve como una fila con la columna ERROR.
        if (dt.Columns.Contains("ERROR"))
            throw new InvalidOperationException($"SQL Error: {(dt.Rows.Count > 0 ? dt.Rows[0]["ERROR"] : "desconocido")}");

        return dt.Rows.Count == 0 ? 0 : Convert.ToInt32(dt.Rows[^1]["IdAl"]);
    }

    public async Task<AlumnoFoto?> ObtenerFotoAsync(string cedula, CancellationToken ct = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await using var command = new SqlCommand(
            "SELECT TOP 1 IdAl, Foto FROM dbo.Alumnos WHERE Cedula = @Cedula", connection);
        command.Parameters.Add("@Cedula", SqlDbType.VarChar, 25).Value = cedula;

        await connection.OpenAsync(ct);
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
            return null;

        return new AlumnoFoto(Convert.ToInt32(reader["IdAl"]), reader["Foto"] as byte[]);
    }
}
