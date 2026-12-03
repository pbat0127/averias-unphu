using AveriasUnphu.Web.Datos;
using AveriasUnphu.Web.Dominio;
using Microsoft.Extensions.DependencyInjection;

namespace AveriasUnphu.Pruebas.Apoyo;

/// <summary>
/// Reemplaza a SQL Server en las pruebas. Trae los mismos catálogos que db/02_catalogos.sql
/// (resumidos) para que las pruebas no dependan de tener una base de datos instalada.
/// </summary>
public sealed class DatosEnMemoria
{
    public CatalogosEnMemoria Catalogos { get; } = new();
    public SolicitudesEnMemoria Solicitudes { get; }

    public DatosEnMemoria() => Solicitudes = new SolicitudesEnMemoria(Catalogos);

    public void Registrar(IServiceCollection servicios)
    {
        servicios.AddSingleton<IRepositorioCatalogos>(Catalogos);
        servicios.AddSingleton<IRepositorioSolicitudes>(Solicitudes);
    }
}

public sealed class CatalogosEnMemoria : IRepositorioCatalogos
{
    public static readonly Aula L101 = new(1, "202101", "Laboratorio de informática", "Edificio 202", "Laboratorio");
    public static readonly Aula L103 = new(2, "202103", "Laboratorio de informática", "Edificio 202", "Laboratorio");
    public static readonly Aula LabRedes = new(3, "202106", "Laboratorio de redes", "Edificio 202", "Laboratorio");

    public static readonly CategoriaEquipo Proyector = new(1, "Proyector", "Alta");
    public static readonly CategoriaEquipo Aire = new(2, "Aire acondicionado", "Media");
    public static readonly CategoriaEquipo Pizarra = new(3, "Pizarra", "Baja");

    public static readonly Usuario Docente = new(1, "Docente de prueba", Perfiles.Reportante);
    public static readonly Usuario Tecnico = new(2, "Técnico de mantenimiento", Perfiles.Mantenimiento);

    /// <summary>Contraseña de los usuarios de prueba (la misma de db/02_catalogos.sql).</summary>
    public const string ClavePrueba = "Prueba2026!";
    public const string CorreoDocente = "docente.prueba@averias.local";
    public const string CorreoTecnico = "tecnico.prueba@averias.local";

    private static readonly string HashPrueba = Claves.Hash(ClavePrueba);

    private readonly List<Aula> _aulas = [L101, L103, LabRedes];
    private readonly List<CategoriaEquipo> _categorias = [Proyector, Aire, Pizarra];
    private readonly List<Usuario> _usuarios = [Docente, Tecnico];

    public Task<IReadOnlyList<Aula>> ListarAulasAsync() => Task.FromResult<IReadOnlyList<Aula>>(_aulas);
    public Task<IReadOnlyList<CategoriaEquipo>> ListarCategoriasAsync() => Task.FromResult<IReadOnlyList<CategoriaEquipo>>(_categorias);

    public Task<IReadOnlyList<Usuario>> ListarUsuariosAsync(string? perfil) =>
        Task.FromResult<IReadOnlyList<Usuario>>(_usuarios.Where(u => perfil is null || u.Perfil == perfil).ToList());

    public Task<Aula?> ObtenerAulaAsync(int id) => Task.FromResult(_aulas.FirstOrDefault(a => a.Id == id));
    public Task<CategoriaEquipo?> ObtenerCategoriaAsync(int id) => Task.FromResult(_categorias.FirstOrDefault(c => c.Id == id));
    public Task<Usuario?> ObtenerUsuarioAsync(int id) => Task.FromResult(_usuarios.FirstOrDefault(u => u.Id == id));

    public Task<CuentaUsuario?> BuscarCuentaAsync(string correo) => Task.FromResult(correo switch
    {
        CorreoDocente => new CuentaUsuario(Docente, CorreoDocente, HashPrueba),
        CorreoTecnico => new CuentaUsuario(Tecnico, CorreoTecnico, HashPrueba),
        _ => (CuentaUsuario?)null,
    });
}
