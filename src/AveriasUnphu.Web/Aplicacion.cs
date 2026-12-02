using AveriasUnphu.Web.Api;
using AveriasUnphu.Web.Datos;
using AveriasUnphu.Web.Dominio;
using AveriasUnphu.Web.Servicios;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace AveriasUnphu.Web;

/// <summary>
/// Arma la aplicación web: servicios, inicio de sesión, archivos estáticos (wwwroot) y rutas de la API.
/// </summary>
public static class Aplicacion
{
    /// <param name="args">Argumentos de la línea de comandos.</param>
    /// <param name="registrarDatos">
    /// Permite a las pruebas reemplazar el acceso a SQL Server por repositorios en memoria.
    /// Si es null, se usa SQL Server con la cadena de conexión "AveriasUnphu".
    /// </param>
    public static WebApplication Crear(string[] args, Action<IServiceCollection>? registrarDatos = null)
    {
        var builder = WebApplication.CreateBuilder(args);

        if (registrarDatos is null)
        {
            builder.Services.AddSingleton<ConexionSql>();
            builder.Services.AddScoped<IRepositorioCatalogos, RepositorioCatalogosSql>();
            builder.Services.AddScoped<IRepositorioSolicitudes, RepositorioSolicitudesSql>();
        }
        else
        {
            registrarDatos(builder.Services);
        }

        builder.Services.AddScoped<ServicioSolicitudes>();
        builder.Services.AddScoped<ServicioSeguimiento>();
        builder.Services.AddProblemDetails();

        // Inicio de sesión con cookie. Como es una API, en lugar de redirigir a una página
        // responde 401 (sin sesión) o 403 (perfil sin permiso) y la página decide qué mostrar.
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(opciones =>
            {
                opciones.Cookie.Name = "averias.sesion";
                opciones.Cookie.HttpOnly = true;
                opciones.Cookie.SameSite = SameSiteMode.Strict;
                opciones.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                opciones.ExpireTimeSpan = TimeSpan.FromHours(8);
                opciones.SlidingExpiration = true;
                opciones.Events.OnRedirectToLogin = c =>
                {
                    c.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                opciones.Events.OnRedirectToAccessDenied = c =>
                {
                    c.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            });

        // Permisos por perfil: Reportante registra averías y Mantenimiento gestiona la bandeja.
        builder.Services.AddAuthorizationBuilder()
            .AddPolicy(Perfiles.Reportante, p => p.RequireRole(Perfiles.Reportante))
            .AddPolicy(Perfiles.Mantenimiento, p => p.RequireRole(Perfiles.Mantenimiento));

        var app = builder.Build();

        app.UseExceptionHandler();
        app.UseDefaultFiles();
        app.UseStaticFiles();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapGet("/salud", () => Results.Ok(new { estado = "activo" }));
        app.MapApiSesion();
        app.MapApiCatalogos();
        app.MapApiSolicitudes();

        return app;
    }
}
