using System.Net;
using System.Net.Http.Json;
using AveriasUnphu.Pruebas.Apoyo;
using AveriasUnphu.Web.Api;
using AveriasUnphu.Web.Dominio;
using static AveriasUnphu.Pruebas.Apoyo.CatalogosEnMemoria;

namespace AveriasUnphu.Pruebas;

/// <summary>Cierre de solicitudes: resolver con comentario y desestimar con la razón (v0.3.0-beta).</summary>
public class PruebasCierre
{
    private static Task<HttpResponseMessage> Cambiar(ServidorDePrueba servidor, int id, string estado, string? comentario = null) =>
        servidor.ClienteMantenimiento.PatchAsJsonAsync($"/api/solicitudes/{id}/estado", new { estado, comentario });

    private static async Task<string> PrimerError(HttpResponseMessage r) =>
        (await r.Content.ReadFromJsonAsync<RespuestaErrores>())!.Errores[0];

    [Fact]
    public async Task Al_resolver_guarda_el_comentario_y_quien_la_cerro()
    {
        await using var servidor = await ServidorDePrueba.IniciarAsync();
        var s = servidor.Datos.Solicitudes.Agregar(A101, Proyector, Estados.EnProceso);

        var r = await Cambiar(servidor, s.Id, Estados.Resuelta, "  Se cambió la lámpara del proyector.  ");
        var resuelta = await r.Content.ReadFromJsonAsync<Solicitud>();

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(Estados.Resuelta, resuelta!.Estado);
        Assert.Equal("Se cambió la lámpara del proyector.", resuelta.ComentarioCierre);
        Assert.Equal(Tecnico.Nombre, resuelta.CerradaPor);
        Assert.NotNull(resuelta.FechaResolucion);
    }

    [Fact]
    public async Task Resolver_sin_comentario_tambien_se_permite()
    {
        await using var servidor = await ServidorDePrueba.IniciarAsync();
        var s = servidor.Datos.Solicitudes.Agregar(A101, Proyector, Estados.EnProceso);

        var r = await Cambiar(servidor, s.Id, Estados.Resuelta);
        var resuelta = await r.Content.ReadFromJsonAsync<Solicitud>();

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Null(resuelta!.ComentarioCierre);
        Assert.Equal(Tecnico.Nombre, resuelta.CerradaPor);
    }

    [Theory]
    [InlineData(Estados.Pendiente)]
    [InlineData(Estados.EnProceso)]
    public async Task Una_solicitud_activa_se_puede_desestimar_con_la_razon(string estadoActual)
    {
        await using var servidor = await ServidorDePrueba.IniciarAsync();
        var s = servidor.Datos.Solicitudes.Agregar(A101, Proyector, estadoActual);

        var r = await Cambiar(servidor, s.Id, Estados.Desestimada, "No es una avería: el proyector estaba apagado.");
        var desestimada = await r.Content.ReadFromJsonAsync<Solicitud>();

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(Estados.Desestimada, desestimada!.Estado);
        Assert.Equal("No es una avería: el proyector estaba apagado.", desestimada.ComentarioCierre);
        Assert.Equal(Tecnico.Nombre, desestimada.CerradaPor);
        Assert.NotNull(desestimada.FechaResolucion);
    }

    [Theory]
    [InlineData((string?)null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("No sirve")]
    public async Task Desestimar_sin_una_razon_suficiente_responde_400_y_no_cambia_nada(string? razon)
    {
        await using var servidor = await ServidorDePrueba.IniciarAsync();
        var s = servidor.Datos.Solicitudes.Agregar(A101, Proyector, Estados.Pendiente);

        var r = await Cambiar(servidor, s.Id, Estados.Desestimada, razon);

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("razón", await PrimerError(r));
        Assert.Equal(Estados.Pendiente, (await servidor.Datos.Solicitudes.ObtenerAsync(s.Id))!.Estado);
    }

    [Theory]
    [InlineData(Estados.Resuelta, Estados.Desestimada)]
    [InlineData(Estados.Desestimada, Estados.Pendiente)]
    [InlineData(Estados.Desestimada, Estados.EnProceso)]
    public async Task Una_solicitud_cerrada_ya_no_cambia(string cerrada, string intento)
    {
        await using var servidor = await ServidorDePrueba.IniciarAsync();
        var s = servidor.Datos.Solicitudes.Agregar(A101, Proyector, cerrada);

        var r = await Cambiar(servidor, s.Id, intento, "Intento de cambio después del cierre.");

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains($"ya está {cerrada}", await PrimerError(r));
    }

    [Fact]
    public async Task Un_comentario_de_mas_de_500_caracteres_responde_400()
    {
        await using var servidor = await ServidorDePrueba.IniciarAsync();
        var s = servidor.Datos.Solicitudes.Agregar(A101, Proyector, Estados.EnProceso);

        var r = await Cambiar(servidor, s.Id, Estados.Resuelta, new string('x', 501));

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal(Estados.EnProceso, (await servidor.Datos.Solicitudes.ObtenerAsync(s.Id))!.Estado);
    }

    [Fact]
    public async Task Al_pasar_a_En_proceso_no_se_guarda_comentario_de_cierre()
    {
        await using var servidor = await ServidorDePrueba.IniciarAsync();
        var s = servidor.Datos.Solicitudes.Agregar(A101, Proyector, Estados.Pendiente);

        var r = await Cambiar(servidor, s.Id, Estados.EnProceso, "Voy en camino.");
        var enProceso = await r.Content.ReadFromJsonAsync<Solicitud>();

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Null(enProceso!.ComentarioCierre);
        Assert.Null(enProceso.CerradaPor);
    }

    [Fact]
    public async Task Una_solicitud_desestimada_permite_volver_a_reportar_la_averia()
    {
        await using var servidor = await ServidorDePrueba.IniciarAsync();
        var reporte = new { aulaId = A101.Id, categoriaId = Proyector.Id, impacto = Impactos.ImpideLaClase, descripcion = "El proyector no enciende." };
        var primera = await (await servidor.Cliente.PostAsJsonAsync("/api/solicitudes", reporte)).Content.ReadFromJsonAsync<Solicitud>();

        await Cambiar(servidor, primera!.Id, Estados.Desestimada, "Reporte de prueba enviado por error.");
        var nueva = await servidor.Cliente.PostAsJsonAsync("/api/solicitudes", reporte);

        Assert.Equal(HttpStatusCode.Created, nueva.StatusCode);
    }

    [Fact]
    public async Task La_bandeja_filtra_las_desestimadas()
    {
        await using var servidor = await ServidorDePrueba.IniciarAsync();
        var d = servidor.Datos.Solicitudes;
        d.Agregar(A101, Proyector, Estados.Pendiente);
        var desestimada = d.Agregar(A201, Aire, Estados.Desestimada);

        var lista = await servidor.ClienteMantenimiento.GetFromJsonAsync<List<Solicitud>>("/api/solicitudes?estado=Desestimada");
        var activas = await servidor.ClienteMantenimiento.GetFromJsonAsync<List<Solicitud>>("/api/solicitudes?estado=activas");

        Assert.Equal(desestimada.Id, Assert.Single(lista!).Id);
        Assert.DoesNotContain(activas!, s => s.Estado == Estados.Desestimada);
    }

    [Fact]
    public async Task El_perfil_Reportante_no_puede_desestimar()
    {
        await using var servidor = await ServidorDePrueba.IniciarAsync();
        var s = servidor.Datos.Solicitudes.Agregar(A101, Proyector, Estados.Pendiente);

        var r = await servidor.Cliente.PatchAsJsonAsync($"/api/solicitudes/{s.Id}/estado",
            new { estado = Estados.Desestimada, comentario = "No me parece una avería real." });

        Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
        Assert.Equal(Estados.Pendiente, (await servidor.Datos.Solicitudes.ObtenerAsync(s.Id))!.Estado);
    }
}
