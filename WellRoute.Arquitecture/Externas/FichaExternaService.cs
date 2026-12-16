using Microsoft.EntityFrameworkCore;
using WellRoute.Arquitecture.Paises;
using WellRoute.DataAccess.Context;
using WellRoute.Models.Dtos;

namespace WellRoute.Arquitecture.Externas;

public interface IFichaExternaService
{
    Task<ResultadoOperacion<ClimaDto>> ObtenerClimaAsync(int destinoId, CancellationToken ct);

    Task<ResultadoOperacion<List<LugarDto>>> ObtenerLugaresAsync(int destinoId, CancellationToken ct);

    Task<ResultadoOperacion<CuandoIrDto>> ObtenerCuandoIrAsync(int destinoId, CancellationToken ct);

    Task<ResultadoOperacion<FeriadosDto>> ObtenerFeriadosAsync(int destinoId, CancellationToken ct);

    Task<ResultadoOperacion<SismosDto>> ObtenerSismosAsync(int destinoId, CancellationToken ct);

    Task<ResultadoOperacion<List<LugarEmblematicoDto>>> ObtenerEmblematicosAsync(int destinoId, CancellationToken ct);

    Task<ResultadoOperacion<List<FotoDestinoDto>>> ObtenerFotosAsync(int destinoId, CancellationToken ct);

    Task<ResultadoOperacion<List<VideoDestinoDto>>> ObtenerVideosAsync(int destinoId, CancellationToken ct);
}

// Junta los datos de APIs externas que se muestran en la ficha de un destino.
// Si una API externa falla, la ficha sigue funcionando: solo esa sección queda sin datos.
public sealed class FichaExternaService(
    WellRouteDbContext db,
    IGeocodificacionService geocodificacion,
    IClimaService clima,
    ILugaresService lugares,
    IClimaHistoricoService climaHistorico,
    IFeriadosService feriados,
    ISismosService sismos,
    IEmblematicosService emblematicos,
    IFotosService fotos,
    IVideosService videos,
    IPaisService paises) : IFichaExternaService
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

    public async Task<ResultadoOperacion<CuandoIrDto>> ObtenerCuandoIrAsync(int destinoId, CancellationToken ct)
    {
        var (ubicacion, error) = await ResolverUbicacionAsync<CuandoIrDto>(destinoId, ct);
        if (ubicacion is null)
            return error!;

        var datos = await climaHistorico.ObtenerAsync(ubicacion, ct);

        return datos is null
            ? ResultadoOperacion<CuandoIrDto>.Fallo(EstadoOperacion.NoDisponible, "El historial del clima no está disponible por ahora.")
            : ResultadoOperacion<CuandoIrDto>.Ok(datos);
    }

    public async Task<ResultadoOperacion<FeriadosDto>> ObtenerFeriadosAsync(int destinoId, CancellationToken ct)
    {
        var (destino, error) = await ResolverDestinoAsync<FeriadosDto>(destinoId, ct);
        if (destino is null)
            return error!;

        // Nager.Date trabaja con el código ISO del país, que sale de REST Countries.
        var consulta = await paises.ObtenerAsync(destino.Pais, ct);

        if (consulta.Estado != EstadoConsultaPais.Exitoso || consulta.Datos is null ||
            string.IsNullOrWhiteSpace(consulta.Datos.CodigoIso2))
        {
            return ResultadoOperacion<FeriadosDto>.Fallo(
                EstadoOperacion.NoDisponible, "No se pudo identificar el país para consultar sus feriados.");
        }

        var proximos = await feriados.ObtenerProximosAsync(consulta.Datos.CodigoIso2, ct);

        return proximos is null
            ? ResultadoOperacion<FeriadosDto>.Fallo(EstadoOperacion.NoDisponible, "Los feriados no están disponibles por ahora.")
            : ResultadoOperacion<FeriadosDto>.Ok(new FeriadosDto
            {
                CodigoPais = consulta.Datos.CodigoIso2,
                Pais = consulta.Datos.Nombre,
                Proximos = proximos
            });
    }

    public async Task<ResultadoOperacion<SismosDto>> ObtenerSismosAsync(int destinoId, CancellationToken ct)
    {
        var (ubicacion, error) = await ResolverUbicacionAsync<SismosDto>(destinoId, ct);
        if (ubicacion is null)
            return error!;

        var datos = await sismos.ObtenerAsync(ubicacion, ct);

        return datos is null
            ? ResultadoOperacion<SismosDto>.Fallo(EstadoOperacion.NoDisponible, "Los datos de sismos no están disponibles por ahora.")
            : ResultadoOperacion<SismosDto>.Ok(datos);
    }

    public async Task<ResultadoOperacion<List<LugarEmblematicoDto>>> ObtenerEmblematicosAsync(
        int destinoId, CancellationToken ct)
    {
        var (ubicacion, error) = await ResolverUbicacionAsync<List<LugarEmblematicoDto>>(destinoId, ct);
        if (ubicacion is null)
            return error!;

        var datos = await emblematicos.BuscarAsync(ubicacion, ct);

        return datos is null
            ? ResultadoOperacion<List<LugarEmblematicoDto>>.Fallo(
                EstadoOperacion.NoDisponible, "Los lugares emblemáticos no están disponibles por ahora.")
            : ResultadoOperacion<List<LugarEmblematicoDto>>.Ok(datos);
    }

    public async Task<ResultadoOperacion<List<FotoDestinoDto>>> ObtenerFotosAsync(int destinoId, CancellationToken ct)
    {
        var (destino, error) = await ResolverDestinoAsync<List<FotoDestinoDto>>(destinoId, ct);
        if (destino is null)
            return error!;

        var datos = await fotos.BuscarAsync($"{destino.Nombre} {destino.Pais}", ct);

        return datos is null
            ? ResultadoOperacion<List<FotoDestinoDto>>.Fallo(EstadoOperacion.NoDisponible, "Las fotos no están disponibles por ahora.")
            : ResultadoOperacion<List<FotoDestinoDto>>.Ok(datos);
    }

    public async Task<ResultadoOperacion<List<VideoDestinoDto>>> ObtenerVideosAsync(int destinoId, CancellationToken ct)
    {
        var (destino, error) = await ResolverDestinoAsync<List<VideoDestinoDto>>(destinoId, ct);
        if (destino is null)
            return error!;

        var datos = await videos.BuscarAsync($"{destino.Nombre} {destino.Pais} guía de viaje", ct);

        return datos is null
            ? ResultadoOperacion<List<VideoDestinoDto>>.Fallo(EstadoOperacion.NoDisponible, "Los videos no están disponibles por ahora.")
            : ResultadoOperacion<List<VideoDestinoDto>>.Ok(datos);
    }

    private sealed record DatosDestino(string Nombre, string Pais);

    private async Task<(DatosDestino? Destino, ResultadoOperacion<T>? Error)> ResolverDestinoAsync<T>(
        int destinoId, CancellationToken ct)
    {
        var destino = await db.Destinos
            .AsNoTracking()
            .Where(d => d.DestinoID == destinoId && d.Activo)
            .Select(d => new DatosDestino(d.Nombre, d.Pais))
            .FirstOrDefaultAsync(ct);

        if (destino is null)
            return (null, ResultadoOperacion<T>.Fallo(EstadoOperacion.NoEncontrado, "El destino no existe."));

        return (destino, null);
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
