using fotosmigracion.Models;
using fotosmigracion.Repository;
using fotosmigracion.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using System.Text.RegularExpressions;

namespace fotosmigracion.Controllers;

public partial class FotosController : Controller
{
    private readonly ICarpetaFotos _carpeta;
    private readonly IFotoService _fotos;
    private readonly IRepositoryPhotos _repositorio;
    private readonly IReduceImageSizeService _reductor;
    private readonly FotosOptions _options;
    private readonly ILogger<FotosController> _logger;

    public FotosController(ICarpetaFotos carpeta, IFotoService fotos, IRepositoryPhotos repositorio,
        IReduceImageSizeService reductor, IOptions<FotosOptions> options, ILogger<FotosController> logger)
    {
        _carpeta = carpeta;
        _fotos = fotos;
        _repositorio = repositorio;
        _reductor = reductor;
        _options = options.Value;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Index(string? buscar, TipoCarpeta carpeta = TipoCarpeta.Pendientes, int pagina = 1)
    {
        if (!_carpeta.Existe(carpeta))
            return View(new ListaFotosViewModel(carpeta, [], buscar, 1, 1, 0,
                $"No se puede abrir la carpeta de fotos ({(carpeta == TipoCarpeta.Procesadas ? _options.CarpetaProcesadas : _options.CarpetaPendientes)}). Avisa a sistemas."));

        var todas = _carpeta.Listar(carpeta, buscar);
        var porPagina = Math.Max(1, _options.PorPagina);
        var paginas = Math.Max(1, (int)Math.Ceiling(todas.Count / (double)porPagina));
        pagina = Math.Clamp(pagina, 1, paginas);

        var visibles = todas.Skip((pagina - 1) * porPagina).Take(porPagina).ToList();
        return View(new ListaFotosViewModel(carpeta, visibles, buscar, pagina, paginas, todas.Count, null));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(string nombre, string? buscar, TipoCarpeta carpeta, CancellationToken ct)
    {
        var foto = _carpeta.Buscar(carpeta, nombre);
        if (foto is null)
            return NotFound("La foto no está en la carpeta.");

        var lista = _carpeta.Listar(carpeta, buscar);
        var i = lista.ToList().FindIndex(f => f.Nombre.Equals(foto.Nombre, StringComparison.OrdinalIgnoreCase));

        bool? existe = null;
        var tieneFoto = false;
        try
        {
            var alumno = await _repositorio.ObtenerFotoAsync(foto.Cedula, ct);
            existe = alumno is not null;
            tieneFoto = alumno?.Foto is { Length: > 0 };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "No se pudo consultar la cédula {Cedula}", foto.Cedula);
        }

        return View(new EditarFotoViewModel(foto, buscar, i + 1, lista.Count,
            i > 0 ? lista[i - 1].Nombre : null,
            i >= 0 && i < lista.Count - 1 ? lista[i + 1].Nombre : null,
            existe, tieneFoto));
    }

    [HttpPost]
    public async Task<IActionResult> Guardar(GuardarFotoRequest datos)
    {
        var foto = _carpeta.Buscar(datos.Carpeta, datos.Nombre);
        if (foto is null)
            return NotFound(new { mensaje = "La foto ya no está en la carpeta. Puede que otra persona la haya procesado." });

        if (foto.Version != datos.Version)
            return Conflict(new { mensaje = "Otra persona modificó esta foto. Recarga la página y vuelve a recortar." });

        var r = await _fotos.RecortarYGuardarAsync(foto,
            new Recorte(datos.X, datos.Y, datos.Ancho, datos.Alto, datos.Rotacion),
            new Mejora(datos.Luz, datos.Contraste, datos.Color, datos.Nitidez));

        if (r.Ok)
            _logger.LogInformation("{Usuario} guardó la foto {Archivo} de {Carpeta}", User.Identity?.Name, foto.Nombre, foto.Carpeta);

        return r.Ok ? Ok(new { mensaje = r.Mensaje }) : UnprocessableEntity(new { mensaje = r.Mensaje });
    }

    [HttpGet]
    public IActionResult Camara(string? cedula) => View(model: cedula?.Trim());

    /// <summary>Guarda en pendientes la captura de la cámara. La base se actualiza después, al recortar y guardar.</summary>
    [HttpPost]
    public async Task<IActionResult> Capturar(string? cedula, IFormFile? imagen, bool reemplazar, CancellationToken ct)
    {
        cedula = cedula?.Trim() ?? "";
        if (!CedulaValida().IsMatch(cedula))
            return BadRequest(new { mensaje = "Escribe una cédula válida." });
        if (imagen is null || imagen.Length == 0)
            return BadRequest(new { mensaje = "No se recibió la foto." });

        try
        {
            if (await _repositorio.ObtenerFotoAsync(cedula, ct) is null)
                return UnprocessableEntity(new { mensaje = $"La cédula {cedula} no existe en la base de datos." });

            if (!reemplazar && _carpeta.BuscarPendiente(cedula) is not null)
                return Conflict(new { mensaje = $"Ya hay una foto de la cédula {cedula} entre las pendientes." });

            using var ms = new MemoryStream();
            await imagen.CopyToAsync(ms, ct);
            using var bitmap = Imagenes.Cargar(ms.ToArray());

            var foto = await _carpeta.GuardarPendienteAsync(cedula, Imagenes.Jpeg(bitmap, 95));
            return Ok(new { url = Url.Action("Editar", new { nombre = foto.Nombre }) });
        }
        catch (InvalidDataException)
        {
            return BadRequest(new { mensaje = "La captura no es una imagen válida." });
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "Error de base de datos al capturar {Cedula}", cedula);
            const int objetoInexistente = 208;
            return StatusCode(500, new
            {
                mensaje = ex.Number == objetoInexistente
                    ? "No se guardó la captura: la base de datos configurada no tiene la tabla Alumnos. Avisa a sistemas."
                    : "No se guardó la captura: no se pudo consultar la base de datos. Avisa a sistemas."
            });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error guardando la captura de {Cedula}", cedula);
            return StatusCode(500, new { mensaje = "No se pudo guardar la captura. Intenta de nuevo." });
        }
    }

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9.\-]{0,24}$")]
    private static partial Regex CedulaValida();

    // "v" es la versión del archivo: solo sirve para que el navegador pida la imagen nueva cuando cambia.
    [HttpGet]
    public IActionResult Miniatura(string nombre, string? v, TipoCarpeta carpeta)
    {
        var foto = _carpeta.Buscar(carpeta, nombre);
        if (foto is null)
            return NotFound();

        try
        {
            var bytes = _reductor.CrearMiniatura(foto.Ruta, 260);
            Response.Headers.CacheControl = v == foto.Version ? "private, max-age=86400" : "no-store";
            return File(bytes, "image/jpeg");
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException)
        {
            _logger.LogWarning("No se pudo leer {Archivo}: {Error}", foto.Nombre, ex.Message);
            return NotFound();
        }
    }

    [HttpGet]
    [ResponseCache(NoStore = true)]
    public IActionResult Original(string nombre, TipoCarpeta carpeta)
    {
        var foto = _carpeta.Buscar(carpeta, nombre);
        return foto is null ? NotFound() : PhysicalFile(foto.Ruta, "image/jpeg");
    }

    [HttpGet]
    [ResponseCache(NoStore = true)]
    public async Task<IActionResult> EnBase(string nombre, TipoCarpeta carpeta, CancellationToken ct)
    {
        var foto = _carpeta.Buscar(carpeta, nombre);
        var alumno = foto is null ? null : await _repositorio.ObtenerFotoAsync(foto.Cedula, ct);
        return alumno?.Foto is { Length: > 0 } bytes ? File(bytes, "image/jpeg") : NotFound();
    }

    [AllowAnonymous]
    [ResponseCache(NoStore = true)]
    public IActionResult Error() => View();
}
