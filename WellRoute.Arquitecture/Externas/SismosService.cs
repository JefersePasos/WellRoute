using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using WellRoute.Models.Dtos;

namespace WellRoute.Arquitecture.Externas;

public interface ISismosService
{
    Task<SismosDto?> ObtenerAsync(UbicacionDto ubicacion, CancellationToken ct);
}

// Sismos recientes cerca del destino con el catálogo del USGS (gratis y sin llave, dominio público).
public sealed class SismosService(
    HttpClient http,
    IMemoryCache cache,
    ILogger<SismosService> logger) : ISismosService
{
    private const int RadioKm = 300;
    private const int Dias = 90;
    private const double MagnitudMinima = 4.0;
    private const int Limite = 100;
    private const int MostrarRecientes = 5;

    public async Task<SismosDto?> ObtenerAsync(UbicacionDto ubicacion, CancellationToken ct)
    {
        var clave = $"sismos:{Formato(ubicacion.Latitud)}:{Formato(ubicacion.Longitud)}";

        if (cache.TryGetValue(clave, out SismosDto? guardados) && guardados is not null)
            return guardados;

        try
        {
            var desde = DateTime.UtcNow.AddDays(-Dias).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            var ruta = "fdsnws/event/1/query?format=geojson" +
                $"&latitude={Formato(ubicacion.Latitud)}&longitude={Formato(ubicacion.Longitud)}" +
                $"&maxradiuskm={RadioKm}&minmagnitude={MagnitudMinima.ToString("0.0", CultureInfo.InvariantCulture)}" +
                $"&starttime={desde}&orderby=time&limit={Limite}";

            using var respuesta = await http.GetAsync(ruta, ct);
            if (!respuesta.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "USGS respondió {Codigo} al pedir los sismos de {Lugar}",
                    (int)respuesta.StatusCode, ubicacion.Nombre);
                return null;
            }

            var sismos = Convertir(await respuesta.Content.ReadAsStringAsync(ct));

            cache.Set(clave, sismos, TimeSpan.FromMinutes(30));
            return sismos;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested &&
            (ex is HttpRequestException or TaskCanceledException or JsonException
                or KeyNotFoundException or InvalidOperationException or FormatException))
        {
            logger.LogWarning(ex, "No se pudieron obtener los sismos de {Lugar}", ubicacion.Nombre);
            return null;
        }
    }

    private static SismosDto Convertir(string json)
    {
        using var documento = JsonDocument.Parse(json);

        var lista = new List<SismoDto>();

        if (documento.RootElement.TryGetProperty("features", out var features) &&
            features.ValueKind == JsonValueKind.Array)
        {
            foreach (var feature in features.EnumerateArray())
            {
                if (!feature.TryGetProperty("properties", out var p))
                    continue;

                if (!p.TryGetProperty("mag", out var mag) || mag.ValueKind != JsonValueKind.Number)
                    continue;

                if (!p.TryGetProperty("time", out var tiempo) || tiempo.ValueKind != JsonValueKind.Number)
                    continue;

                lista.Add(new SismoDto
                {
                    Magnitud = mag.GetDouble(),
                    Lugar = p.TryGetProperty("place", out var lugar) ? lugar.GetString() ?? "Sin ubicación" : "Sin ubicación",
                    Fecha = DateTimeOffset.FromUnixTimeMilliseconds(tiempo.GetInt64()),
                    Url = p.TryGetProperty("url", out var url) ? url.GetString() : null
                });
            }
        }

        return new SismosDto
        {
            RadioKm = RadioKm,
            Dias = Dias,
            MagnitudMinima = MagnitudMinima,
            Total = lista.Count,
            MayorMagnitud = lista.Count == 0 ? null : lista.Max(s => s.Magnitud),
            Recientes = lista.OrderByDescending(s => s.Fecha).Take(MostrarRecientes).ToList()
        };
    }

    private static string Formato(double valor) =>
        Math.Round(valor, 2).ToString("0.##", CultureInfo.InvariantCulture);
}
