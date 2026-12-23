namespace fotosmigracion.Repository;

public interface IRepositoryPhotos
{
    /// <summary>Actualiza la foto y devuelve el IdAl, o 0 si la cédula no existe.</summary>
    Task<int> UpdateAllFotosRepository(string cedula, byte[] newFoto);

    /// <summary>Devuelve el alumno con su foto actual, o null si la cédula no existe.</summary>
    Task<AlumnoFoto?> ObtenerFotoAsync(string cedula, CancellationToken ct = default);
}

public record AlumnoFoto(int IdAl, byte[]? Foto);
