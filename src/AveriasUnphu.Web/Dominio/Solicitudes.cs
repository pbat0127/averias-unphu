namespace AveriasUnphu.Web.Dominio;

/// <summary>
/// Estados de una solicitud. Pendiente y En proceso son estados activos.
/// Resuelta y Desestimada cierran la solicitud: dejan de contar como duplicado.
/// </summary>
public static class Estados
{
    public const string Pendiente = "Pendiente";
    public const string EnProceso = "En proceso";
    public const string Resuelta = "Resuelta";
    public const string Desestimada = "Desestimada";

    public static readonly IReadOnlyList<string> Todos = [Pendiente, EnProceso, Resuelta, Desestimada];
    public static readonly IReadOnlyList<string> Activos = [Pendiente, EnProceso];
    public static readonly IReadOnlyList<string> Cerrados = [Resuelta, Desestimada];

    public static bool EsActivo(string estado) => Activos.Contains(estado);
    public static bool EsCerrado(string estado) => Cerrados.Contains(estado);

    /// <summary>Siguiente estado permitido: Pendiente → En proceso → Resuelta. Null si ya está Resuelta.</summary>
    public static string? Siguiente(string estado) => estado switch
    {
        Pendiente => EnProceso,
        EnProceso => Resuelta,
        _ => null,
    };
}

/// <summary>Cómo afecta la avería a la clase.</summary>
public static class Impactos
{
    public const string ImpideLaClase = "Impide la clase";
    public const string AfectaParcialmente = "Afecta parcialmente";
    public const string NoAfecta = "No afecta";

    public static readonly IReadOnlyList<string> Todos = [ImpideLaClase, AfectaParcialmente, NoAfecta];
}

public static class Prioridades
{
    public const string Alta = "Alta";
    public const string Media = "Media";
    public const string Baja = "Baja";

    public static readonly IReadOnlyList<string> Todas = [Alta, Media, Baja];
}

/// <summary>Datos que envía el formulario para reportar una avería.</summary>
public sealed record NuevaSolicitud(int AulaId, int CategoriaId, int UsuarioId, string? Descripcion, string? Impacto);

/// <summary>Solicitud ya validada, lista para guardar.</summary>
public sealed record SolicitudParaGuardar(
    int AulaId, int CategoriaId, int UsuarioId, string Descripcion, string Impacto, string Prioridad);

/// <summary>
/// Solicitud guardada, con los nombres de aula, categoría y usuario.
/// FechaResolucion es la fecha de cierre (Resuelta o Desestimada); ComentarioCierre y CerradaPor
/// guardan la nota del técnico y quién la cerró.
/// </summary>
public sealed record Solicitud(
    int Id,
    int AulaId,
    string Aula,
    int CategoriaId,
    string Categoria,
    int UsuarioId,
    string ReportadoPor,
    string Descripcion,
    string Impacto,
    string Prioridad,
    string Estado,
    DateTime FechaReporte,
    DateTime? FechaActualizacion,
    DateTime? FechaResolucion,
    string? ComentarioCierre = null,
    string? CerradaPor = null);

/// <summary>Filtros de la bandeja. Estado puede ser un estado, "activas" (Pendiente y En proceso) o null (todas).</summary>
public sealed record FiltroSolicitudes(string? Estado = null, int? AulaId = null, int? CategoriaId = null)
{
    public const string SoloActivas = "activas";
}

/// <summary>
/// La base de datos rechazó la solicitud porque ya hay otra activa para la misma aula y categoría
/// (índice único ux_solicitudes_una_activa). Pasa cuando dos personas envían el mismo reporte a la vez.
/// </summary>
public sealed class SolicitudDuplicadaException(Exception? causa = null)
    : Exception("Ya existe una solicitud activa para esta aula y categoría.", causa);
