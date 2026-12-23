using System.Security.Claims;
using fotosmigracion.Models;
using fotosmigracion.Service;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace fotosmigracion.Controllers;

public class CuentaController : Controller
{
    public const string LimiteIngreso = "ingreso";

    private readonly IAccesoService _acceso;
    private readonly ILogger<CuentaController> _logger;

    public CuentaController(IAccesoService acceso, ILogger<CuentaController> logger)
    {
        _acceso = acceso;
        _logger = logger;
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Ingresar(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
            return Volver(returnUrl);

        return View(new IngresarViewModel { ReturnUrl = returnUrl, UsaDominio = _acceso.UsaDominio });
    }

    [HttpPost, AllowAnonymous, EnableRateLimiting(LimiteIngreso)]
    public async Task<IActionResult> Ingresar(IngresarViewModel datos)
    {
        var r = _acceso.Validar(datos.Usuario ?? "", datos.Clave ?? "", HttpContext.Connection.RemoteIpAddress);
        if (r.Usuario is null)
        {
            _logger.LogWarning("Ingreso rechazado desde {Ip}", HttpContext.Connection.RemoteIpAddress);
            return View(new IngresarViewModel
            {
                Usuario = datos.Usuario, ReturnUrl = datos.ReturnUrl, Error = r.Error, UsaDominio = _acceso.UsaDominio
            });
        }

        var identidad = new ClaimsIdentity([new Claim(ClaimTypes.Name, r.Usuario)], CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identidad));
        _logger.LogInformation("Ingresó {Usuario}", r.Usuario);
        return Volver(datos.ReturnUrl);
    }

    [HttpPost]
    public async Task<IActionResult> Salir()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Ingresar));
    }

    private IActionResult Volver(string? url) =>
        Url.IsLocalUrl(url) ? LocalRedirect(url) : RedirectToAction("Index", "Fotos");
}
