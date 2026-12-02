using System.Security.Claims;
using AveriasUnphu.Web.Datos;
using AveriasUnphu.Web.Dominio;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace AveriasUnphu.Web.Api;

/// <summary>Correo y contraseña que envía la pantalla de inicio de sesión.</summary>
public sealed record DatosInicioSesion(string? Correo, string? Clave);

/// <summary>Usuario con sesión iniciada.</summary>
public sealed record UsuarioSesion(int Id, string Nombre, string Perfil)
{
    public static UsuarioSesion De(ClaimsPrincipal p) => new(
        int.Parse(p.FindFirstValue(ClaimTypes.NameIdentifier)!),
        p.FindFirstValue(ClaimTypes.Name)!,
        p.FindFirstValue(ClaimTypes.Role)!);
}

/// <summary>
/// Inicio y cierre de sesión. La sesión se guarda en una cookie cifrada (HttpOnly, SameSite=Strict)
/// que lleva el número, el nombre y el perfil del usuario.
/// </summary>
public static class ApiSesion
{
    // Hash de una contraseña que nadie conoce. Se verifica cuando el correo no existe,
    // para que la respuesta tarde lo mismo y no revele qué correos están registrados.
    private static readonly string HashFicticio = Claves.Hash(Guid.NewGuid().ToString());

    public static IEndpointRouteBuilder MapApiSesion(this IEndpointRouteBuilder rutas)
    {
        var grupo = rutas.MapGroup("/api/sesion");

        // POST /api/sesion   { "correo": "...", "clave": "..." }
        //   200 → sesión iniciada · 400 → faltan datos · 401 → correo o contraseña incorrectos
        grupo.MapPost("", async (DatosInicioSesion datos, IRepositorioCatalogos catalogos, HttpContext http) =>
        {
            var correo = datos.Correo?.Trim() ?? "";
            var clave = datos.Clave ?? "";
            if (correo.Length == 0 || clave.Length == 0)
                return Results.BadRequest(new RespuestaErrores(new[] { "Escribe tu correo y tu contraseña." }));

            var cuenta = await catalogos.BuscarCuentaAsync(correo);
            var claveCorrecta = Claves.Verificar(clave, cuenta?.ClaveHash ?? HashFicticio);
            if (cuenta is null || !claveCorrecta)
                return Results.Json(new RespuestaErrores(new[] { "Correo o contraseña incorrectos." }),
                    statusCode: StatusCodes.Status401Unauthorized);

            var u = cuenta.Usuario;
            var identidad = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, u.Id.ToString()),
                new Claim(ClaimTypes.Name, u.Nombre),
                new Claim(ClaimTypes.Role, u.Perfil),
            }, CookieAuthenticationDefaults.AuthenticationScheme);
            await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identidad));
            return Results.Ok(new UsuarioSesion(u.Id, u.Nombre, u.Perfil));
        });

        // GET /api/sesion → usuario con sesión iniciada · 401 si no hay sesión
        grupo.MapGet("", (ClaimsPrincipal usuario) => Results.Ok(UsuarioSesion.De(usuario)))
            .RequireAuthorization();

        // POST /api/sesion/salir → cierra la sesión
        grupo.MapPost("/salir", async (HttpContext http) =>
        {
            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.NoContent();
        });

        return rutas;
    }
}
