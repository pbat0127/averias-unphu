using System.Net;
using System.Net.Http.Json;
using AveriasUnphu.Pruebas.Apoyo;
using AveriasUnphu.Web.Api;
using AveriasUnphu.Web.Dominio;
using static AveriasUnphu.Pruebas.Apoyo.CatalogosEnMemoria;

namespace AveriasUnphu.Pruebas;

/// <summary>Inicio de sesión y permisos por perfil (v0.2.0-beta).</summary>
public class PruebasSesion
{
    private static object Reporte(int usuarioId = 0) => new
    {
        aulaId = A101.Id,
        categoriaId = Proyector.Id,
        usuarioId,
        impacto = Impactos.ImpideLaClase,
        descripcion = "El proyector no enciende.",
    };

    [Fact]
    public async Task Inicia_sesion_con_correo_y_contrasena_y_devuelve_el_perfil()
    {
        await using var servidor = await ServidorDePrueba.IniciarAsync();
        var cliente = servidor.NuevoCliente();

        var respuesta = await ServidorDePrueba.IniciarSesionAsync(cliente, CorreoDocente, ClavePrueba);
        var sesion = await cliente.GetFromJsonAsync<UsuarioSesion>("/api/sesion");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(new UsuarioSesion(Docente.Id, Docente.Nombre, Perfiles.Reportante), sesion);
    }

    [Theory]
    [InlineData(CorreoDocente, "otra-clave")]
    [InlineData("nadie@averias.local", ClavePrueba)]
    public async Task Correo_o_contrasena_incorrectos_responden_401_sin_decir_cual(string correo, string clave)
    {
        await using var servidor = await ServidorDePrueba.IniciarAsync();
        var cliente = servidor.NuevoCliente();

        var respuesta = await ServidorDePrueba.IniciarSesionAsync(cliente, correo, clave);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<RespuestaErrores>();
        Assert.Equal("Correo o contraseña incorrectos.", Assert.Single(cuerpo!.Errores));
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/sesion")).StatusCode);
    }

    [Fact]
    public async Task Sin_datos_responde_400()
    {
        await using var servidor = await ServidorDePrueba.IniciarAsync();

        var respuesta = await ServidorDePrueba.IniciarSesionAsync(servidor.NuevoCliente(), "", "");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Theory]
    [InlineData("GET", "/api/catalogos/aulas")]
    [InlineData("GET", "/api/solicitudes/validar?aulaId=1&categoriaId=1")]
    [InlineData("POST", "/api/solicitudes")]
    [InlineData("GET", "/api/solicitudes")]
    [InlineData("PATCH", "/api/solicitudes/1/estado")]
    public async Task Sin_sesion_la_api_responde_401(string metodo, string ruta)
    {
        await using var servidor = await ServidorDePrueba.IniciarAsync();
        servidor.Datos.Solicitudes.Agregar(A101, Proyector, Estados.Pendiente);
        var peticion = new HttpRequestMessage(new HttpMethod(metodo), ruta);
        if (metodo != "GET") peticion.Content = JsonContent.Create(new { estado = Estados.EnProceso });

        var respuesta = await servidor.NuevoCliente().SendAsync(peticion);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.Equal(1, servidor.Datos.Solicitudes.Cantidad);
    }

    [Fact]
    public async Task La_salud_del_servicio_no_pide_sesion()
    {
        await using var servidor = await ServidorDePrueba.IniciarAsync();

        Assert.Equal(HttpStatusCode.OK, (await servidor.NuevoCliente().GetAsync("/salud")).StatusCode);
    }

    [Fact]
    public async Task Reportante_no_puede_ver_la_bandeja_ni_cambiar_estados()
    {
        await using var servidor = await ServidorDePrueba.IniciarAsync();
        var s = servidor.Datos.Solicitudes.Agregar(A101, Proyector, Estados.Pendiente);

        var bandeja = await servidor.Cliente.GetAsync("/api/solicitudes");
        var cambio = await servidor.Cliente.PatchAsJsonAsync($"/api/solicitudes/{s.Id}/estado", new { estado = Estados.EnProceso });

        Assert.Equal(HttpStatusCode.Forbidden, bandeja.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, cambio.StatusCode);
        Assert.Equal(Estados.Pendiente, (await servidor.Datos.Solicitudes.ObtenerAsync(s.Id))!.Estado);
    }

    [Fact]
    public async Task Mantenimiento_no_puede_reportar_averias()
    {
        await using var servidor = await ServidorDePrueba.IniciarAsync();

        var validar = await servidor.ClienteMantenimiento.GetAsync("/api/solicitudes/validar?aulaId=1&categoriaId=1");
        var registro = await servidor.ClienteMantenimiento.PostAsJsonAsync("/api/solicitudes", Reporte(Docente.Id));

        Assert.Equal(HttpStatusCode.Forbidden, validar.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, registro.StatusCode);
        Assert.Equal(0, servidor.Datos.Solicitudes.Cantidad);
    }

    [Fact]
    public async Task El_reporte_queda_a_nombre_del_usuario_de_la_sesion()
    {
        await using var servidor = await ServidorDePrueba.IniciarAsync();

        // El cuerpo intenta registrar la avería a nombre del técnico; se usa el usuario de la sesión.
        var respuesta = await servidor.Cliente.PostAsJsonAsync("/api/solicitudes", Reporte(Tecnico.Id));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var solicitud = await respuesta.Content.ReadFromJsonAsync<Solicitud>();
        Assert.Equal(Docente.Id, solicitud!.UsuarioId);
        Assert.Equal(Docente.Nombre, solicitud.ReportadoPor);
    }

    [Fact]
    public async Task Cerrar_sesion_quita_el_acceso()
    {
        await using var servidor = await ServidorDePrueba.IniciarAsync();

        var salir = await servidor.Cliente.PostAsync("/api/sesion/salir", null);

        Assert.Equal(HttpStatusCode.NoContent, salir.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await servidor.Cliente.GetAsync("/api/sesion")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await servidor.Cliente.GetAsync("/api/catalogos/aulas")).StatusCode);
    }
}

/// <summary>Las contraseñas se guardan como hash con sal, nunca en texto plano.</summary>
public class PruebasClaves
{
    [Fact]
    public void El_hash_verifica_la_contrasena_correcta_y_rechaza_otra()
    {
        var hash = Claves.Hash("Prueba2026!");

        Assert.StartsWith("PBKDF2-SHA256$100000$", hash);
        Assert.DoesNotContain("Prueba2026!", hash);
        Assert.True(Claves.Verificar("Prueba2026!", hash));
        Assert.False(Claves.Verificar("prueba2026!", hash));
    }

    [Fact]
    public void La_misma_contrasena_produce_hashes_distintos_por_la_sal()
    {
        Assert.NotEqual(Claves.Hash("Prueba2026!"), Claves.Hash("Prueba2026!"));
    }

    [Theory]
    [InlineData((string?)null)]
    [InlineData("")]
    [InlineData("texto-plano")]
    [InlineData("PBKDF2-SHA256$100000$no-es-base64$tampoco")]
    public void Un_hash_vacio_o_mal_formado_no_deja_entrar(string? guardado)
    {
        Assert.False(Claves.Verificar("Prueba2026!", guardado));
    }
}
