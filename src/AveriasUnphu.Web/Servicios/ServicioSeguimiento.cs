using AveriasUnphu.Web.Datos;
using AveriasUnphu.Web.Dominio;

namespace AveriasUnphu.Web.Servicios;

public enum TipoCambioEstado { Actualizada, NoEncontrada, Invalido, Conflicto }

public sealed record ResultadoCambioEstado(TipoCambioEstado Tipo, Solicitud? Solicitud, string? Error)
{
    public static ResultadoCambioEstado Actualizada(Solicitud s) => new(TipoCambioEstado.Actualizada, s, null);
    public static ResultadoCambioEstado NoEncontrada() => new(TipoCambioEstado.NoEncontrada, null, "La solicitud no existe.");
    public static ResultadoCambioEstado Invalido(string error) => new(TipoCambioEstado.Invalido, null, error);
    public static ResultadoCambioEstado Conflicto(string error) => new(TipoCambioEstado.Conflicto, null, error);
}

/// <summary>
/// Bandeja de seguimiento del perfil Mantenimiento: listar solicitudes por prioridad,
/// avanzar su estado (Pendiente → En proceso → Resuelta) y cerrarlas con un comentario.
/// Una solicitud activa también se puede desestimar, siempre con la razón.
/// </summary>
public sealed class ServicioSeguimiento(IRepositorioSolicitudes solicitudes)
{
    public const int LargoMaximoComentario = 500;
    public const int LargoMinimoRazon = 10;

    /// <summary>Lista con filtros. Devuelve null si el filtro de estado no es válido.</summary>
    public async Task<IReadOnlyList<Solicitud>?> ListarAsync(FiltroSolicitudes filtro)
    {
        var estado = string.IsNullOrWhiteSpace(filtro.Estado) ? null : filtro.Estado.Trim();
        if (estado is not null && estado != FiltroSolicitudes.SoloActivas && !Estados.Todos.Contains(estado))
            return null;
        return await solicitudes.ListarAsync(filtro with { Estado = estado });
    }

    /// <summary>
    /// Cambia el estado. <paramref name="comentario"/> es la nota de cierre: opcional al resolver
    /// y obligatoria (la razón) al desestimar. <paramref name="usuarioId"/> es quien hace el cambio.
    /// </summary>
    public async Task<ResultadoCambioEstado> CambiarEstadoAsync(int id, string? estadoNuevo, string? comentario = null, int? usuarioId = null)
    {
        if (estadoNuevo is null || !Estados.Todos.Contains(estadoNuevo))
            return ResultadoCambioEstado.Invalido($"Estado desconocido: \"{estadoNuevo}\".");

        comentario = string.IsNullOrWhiteSpace(comentario) ? null : comentario.Trim();
        if (comentario?.Length > LargoMaximoComentario)
            return ResultadoCambioEstado.Invalido($"El comentario no puede pasar de {LargoMaximoComentario} caracteres.");

        var solicitud = await solicitudes.ObtenerAsync(id);
        if (solicitud is null) return ResultadoCambioEstado.NoEncontrada();

        if (Estados.EsCerrado(solicitud.Estado))
            return ResultadoCambioEstado.Invalido(
                $"La solicitud ya está {solicitud.Estado}. Si la avería vuelve, se reporta una nueva.");

        if (estadoNuevo == Estados.Desestimada)
        {
            if (comentario is null || comentario.Length < LargoMinimoRazon)
                return ResultadoCambioEstado.Invalido(
                    $"Escribe la razón para desestimar la solicitud (al menos {LargoMinimoRazon} caracteres).");
        }
        else
        {
            var siguiente = Estados.Siguiente(solicitud.Estado)!;
            if (estadoNuevo != siguiente)
                return ResultadoCambioEstado.Invalido(
                    $"No se puede pasar de {solicitud.Estado} a {estadoNuevo}. El siguiente estado es {siguiente}.");
            if (estadoNuevo != Estados.Resuelta) comentario = null; // el comentario es solo para el cierre
        }

        if (!await solicitudes.ActualizarEstadoAsync(id, solicitud.Estado, estadoNuevo, comentario, usuarioId))
            return ResultadoCambioEstado.Conflicto("La solicitud cambió mientras tanto. Actualice la bandeja.");

        return ResultadoCambioEstado.Actualizada((await solicitudes.ObtenerAsync(id))!);
    }
}
