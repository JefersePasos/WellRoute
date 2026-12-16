using Microsoft.EntityFrameworkCore;
using WellRoute.DataAccess.Context;
using WellRoute.Models.Dtos;

namespace WellRoute.Arquitecture.Externas;

public interface IFichaExternaService
{
    Task<ResultadoOperacion<ClimaDto>> ObtenerClimaAsync(int destinoId, CancellationToken ct);

    Task<ResultadoOperacion<List<LugarDto>>> ObtenerLugaresAsync(int destinoId, CancellationToken ct);
}

// Junta los datos de APIs externas que se muestran en la ficha de un destino.
// Si una API externa falla, la ficha sigue funcionando: solo esa sección queda sin datos.
public sealed class FichaExternaService(
    WellRouteDbContext db,
    IGeocodificacionService geocodificacion,
    IClimaService clima,
    ILugaresService lugares) : IFichaExternaService
{
    public async Task<ResultadoOperacion<ClimaDto>> ObtenerClimaAsync(int destinoId, CancellationToken ct)
    {
        var (ubicacion, error) = await ResolverUbicacionAsync<ClimaDto>(destinoId, ct);
        if (ubicacion is null)
            return error!;

        var datos = await clima.ObtenerAsync(ubicacion, ct);

        return datos is null
            ? ResultadoOperacion<ClimaDto>.Fallo(EstadoOperacion.NoDisponible, "El clima no está disponible por ahora.")
            : ResultadoOperacion<ClimaDto>.Ok(datos);
    }

    public async Task<ResultadoOperacion<List<LugarDto>>> ObtenerLugaresAsync(int destinoId, CancellationToken ct)
    {
        var (ubicacion, error) = await ResolverUbicacionAsync<List<LugarDto>>(destinoId, ct);
        if (ubicacion is null)
            return error!;

        var datos = await lugares.BuscarCercanosAsync(ubicacion, ct);

        return datos is null
            ? ResultadoOperacion<List<LugarDto>>.Fallo(EstadoOperacion.NoDisponible, "Los lugares cercanos no están disponibles por ahora.")
            : ResultadoOperacion<List<LugarDto>>.Ok(datos);
    }

    private async Task<(UbicacionDto? Ubicacion, ResultadoOperacion<T>? Error)> ResolverUbicacionAsync<T>(
        int destinoId, CancellationToken ct)
    {
        var destino = await db.Destinos
            .AsNoTracking()
            .Where(d => d.DestinoID == destinoId && d.Activo)
            .Select(d => new { d.Nombre, d.Pais })
            .FirstOrDefaultAsync(ct);

        if (destino is null)
            return (null, ResultadoOperacion<T>.Fallo(EstadoOperacion.NoEncontrado, "El destino no existe."));

        var ubicacion = await geocodificacion.ObtenerUbicacionAsync(destino.Nombre, destino.Pais, ct);

        if (ubicacion is null)
            return (null, ResultadoOperacion<T>.Fallo(
                EstadoOperacion.NoDisponible, "No se pudo ubicar el destino en el mapa."));

        return (ubicacion, null);
    }
}
