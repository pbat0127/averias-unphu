using System.Net;
using System.Net.Http.Json;
using AveriasUnphu.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace AveriasUnphu.Pruebas.Apoyo;

/// <summary>
/// Levanta la aplicación real en un puerto libre, con datos en memoria en lugar de SQL Server,
/// y entrega clientes HTTP que guardan la cookie de sesión, como lo haría el navegador.
/// </summary>
public sealed class ServidorDePrueba : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly List<HttpClient> _clientes = [];

    /// <summary>Cliente con sesión del Docente de prueba (perfil Reportante).</summary>
    public HttpClient Cliente { get; }

    /// <summary>Cliente con sesión del Técnico de mantenimiento (perfil Mantenimiento).</summary>
    public HttpClient ClienteMantenimiento { get; }

    public DatosEnMemoria Datos { get; }

    private ServidorDePrueba(WebApplication app, DatosEnMemoria datos)
    {
        _app = app;
        Datos = datos;
        Cliente = NuevoCliente();
        ClienteMantenimiento = NuevoCliente();
    }

    /// <summary>Cliente nuevo, sin sesión iniciada, con su propia cookie.</summary>
    public HttpClient NuevoCliente()
    {
        var cliente = new HttpClient(new SocketsHttpHandler { CookieContainer = new CookieContainer() })
        {
            BaseAddress = new Uri(_app.Urls.First()),
        };
        _clientes.Add(cliente);
        return cliente;
    }

    /// <summary>Inicia sesión con el cliente y devuelve la respuesta del servidor.</summary>
    public static Task<HttpResponseMessage> IniciarSesionAsync(HttpClient cliente, string correo, string clave) =>
        cliente.PostAsJsonAsync("/api/sesion", new { correo, clave });

    private async Task IniciarSesionesAsync()
    {
        (await IniciarSesionAsync(Cliente, CatalogosEnMemoria.CorreoDocente, CatalogosEnMemoria.ClavePrueba)).EnsureSuccessStatusCode();
        (await IniciarSesionAsync(ClienteMantenimiento, CatalogosEnMemoria.CorreoTecnico, CatalogosEnMemoria.ClavePrueba)).EnsureSuccessStatusCode();
    }

    public static async Task<ServidorDePrueba> IniciarAsync(DatosEnMemoria? datos = null)
    {
        datos ??= new DatosEnMemoria();
        var app = Aplicacion.Crear(
            ["--urls=http://127.0.0.1:0", "--environment=Testing", "--Logging:LogLevel:Default=Warning", "--Logging:LogLevel:Microsoft.AspNetCore.StaticFiles=Error"],
            datos.Registrar);
        await app.StartAsync();
        var servidor = new ServidorDePrueba(app, datos);
        await servidor.IniciarSesionesAsync();
        return servidor;
    }

    public async ValueTask DisposeAsync()
    {
        _clientes.ForEach(c => c.Dispose());
        await _app.StopAsync();
        await _app.DisposeAsync();
    }
}
