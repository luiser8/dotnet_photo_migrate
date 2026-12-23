using fotosmigracion.Db;
using fotosmigracion.DT;
using fotosmigracion.Repository;
using fotosmigracion.Service;
using System.Threading.RateLimiting;
using fotosmigracion.Controllers;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("Falta ConnectionStrings:DefaultConnection en la configuración.");

builder.Services.AddOptions<FotosOptions>()
    .Bind(builder.Configuration.GetSection("Fotos"))
    .Validate(o => !string.IsNullOrWhiteSpace(o.CarpetaPendientes) && !string.IsNullOrWhiteSpace(o.CarpetaProcesadas)
            && o.CarpetasDistintas,
        "Fotos:CarpetaPendientes y Fotos:CarpetaProcesadas son obligatorias y deben ser carpetas distintas.")
    .Validate(o => Path.IsPathFullyQualified(o.CarpetaPendientes) && Path.IsPathFullyQualified(o.CarpetaProcesadas),
        "Las carpetas de Fotos no son rutas completas para este sistema operativo. Active en appsettings.json el par que corresponde (Windows, Linux o macOS).")
    .ValidateOnStart();

builder.Services.AddOptions<DominioOptions>()
    .Bind(builder.Configuration.GetSection("Dominio"))
    .Validate(o => !o.Habilitado || !string.IsNullOrWhiteSpace(o.Nombre),
        "Con Dominio:Habilitado se requiere Dominio:Nombre.")
    .Validate(o => !o.Habilitado || o.Ldaps || OperatingSystem.IsWindows(),
        "Fuera de Windows, el ingreso por dominio requiere Dominio:Ldaps = true.")
    .ValidateOnStart();
builder.Services.Configure<UsuarioGenericoOptions>(builder.Configuration.GetSection("UsuarioGenerico"));
builder.Services.AddSingleton<IAccesoService, AccesoService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.LoginPath = "/Cuenta/Ingresar";
    o.Cookie.Name = "fotos.sesion";
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.SlidingExpiration = false;
    o.Events.OnRedirectToLogin = ctx =>
    {
        if (HttpMethods.IsGet(ctx.Request.Method))
        {
            ctx.Response.Redirect(ctx.RedirectUri);
            return Task.CompletedTask;
        }
        // Los guardados se hacen con fetch: necesitan un error, no la página de ingreso.
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return ctx.Response.WriteAsJsonAsync(new { mensaje = "Tu sesión venció. Recarga la página para ingresar de nuevo." });
    };
});

// Todo requiere sesión, salvo lo marcado con [AllowAnonymous].
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddRateLimiter(o =>
{
    o.AddPolicy(CuentaController.LimiteIngreso, ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
    o.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        ctx.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await ctx.HttpContext.Response.WriteAsync("Demasiados intentos. Espera un minuto y vuelve a probar.", ct);
    };
});

builder.Services.AddSingleton<IConnectionFactory>(new ConnectionFactory(connectionString));
builder.Services.AddScoped<IDataTableExecute, DataTableExecute>();
builder.Services.AddScoped<IRepositoryPhotos, RepositoryPhotos>();
builder.Services.AddSingleton<IReduceImageSizeService, ReduceImageSizeService>();
builder.Services.AddSingleton<ICarpetaFotos, CarpetaFotos>();
builder.Services.AddScoped<IFotoService, FotoService>();

builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

var app = builder.Build();

if (!app.Services.GetRequiredService<IAccesoService>().UsaDominio)
    app.Logger.LogWarning("Ingreso por dominio desactivado: se entra con el usuario genérico de appsettings.json.");

var fotos = app.Services.GetRequiredService<IOptions<FotosOptions>>().Value;
foreach (var carpeta in new[] { fotos.CarpetaProcesadas, fotos.CarpetaPendientes })
{
    try
    {
        Directory.CreateDirectory(carpeta);
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
    {
        // Por ejemplo, la unidad de red no está conectada: el listado muestra el aviso.
        app.Logger.LogWarning("No se pudo crear la carpeta {Carpeta}: {Error}", carpeta, ex.Message);
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Fotos/Error");
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Fotos}/{action=Index}");

app.Run();
