using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using WellRoute.Models.Dtos;

namespace WellRoute.Arquitecture.Externas;

public interface IGeocodificacionService
{
    Task<UbicacionDto?> ObtenerUbicacionAsync(string nombre, string pais, CancellationToken ct);
}

// Busca las coordenadas de un destino con la geocodificación gratuita de Open-Meteo (sin llave).
public sealed class GeocodificacionService(
    HttpClient http,
    IMemoryCache cache,
    ILogger<GeocodificacionService> logger) : IGeocodificacionService
{
    public async Task<UbicacionDto?> ObtenerUbicacionAsync(string nombre, string pais, CancellationToken ct)
    {
        var clave = $"geo:{Normalizar(nombre)}|{Normalizar(pais)}";

        if (cache.TryGetValue(clave, out UbicacionDto? guardada))
            return guardada;

        try
        {
            var ruta = $"v1/search?name={Uri.EscapeDataString(nombre)}&count=10&language=es&format=json";

            using var respuesta = await http.GetAsync(ruta, ct);
            if (!respuesta.IsSuccessStatusCode)
                return null;

            using var documento = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync(ct));

            if (!documento.RootElement.TryGetProperty("results", out var resultados) ||
                resultados.ValueKind != JsonValueKind.Array ||
                resultados.GetArrayLength() == 0)
            {
                // Se recuerda que no hay resultado para no repetir la consulta a cada rato.
                cache.Set<UbicacionDto?>(clave, null, TimeSpan.FromMinutes(10));
                return null;
            }

            // Se prefiere el resultado cuyo país coincide con el del destino.
            var elegido = resultados[0];
            var paisBuscado = Normalizar(pais);

            foreach (var candidato in resultados.EnumerateArray())
            {
                if (candidato.TryGetProperty("country", out var paisCandidato) &&
                    Normalizar(paisCandidato.GetString() ?? string.Empty) == paisBuscado)
                {
                    elegido = candidato;
                    break;
                }
            }

            var ubicacion = new UbicacionDto
            {
                Nombre = elegido.GetProperty("name").GetString() ?? nombre,
                Pais = elegido.TryGetProperty("country", out var p) ? p.GetString() : null,
                Latitud = elegido.GetProperty("latitude").GetDouble(),
                Longitud = elegido.GetProperty("longitude").GetDouble(),
                ZonaHoraria = elegido.TryGetProperty("timezone", out var z) ? z.GetString() : null
            };

            cache.Set<UbicacionDto?>(clave, ubicacion, TimeSpan.FromHours(24));
            return ubicacion;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested &&
            (ex is HttpRequestException or TaskCanceledException or JsonException
                or KeyNotFoundException or InvalidOperationException))
        {
            logger.LogWarning(ex, "No se pudo geocodificar el destino {Nombre}", nombre);
            return null;
        }
    }

    // Minúsculas y sin tildes, para comparar "Francia" con "francia" o "México" con "Mexico".
    private static string Normalizar(string texto)
    {
        var descompuesto = texto.Trim().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(descompuesto.Length);

        foreach (var c in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }

        return sb.ToString().ToLowerInvariant();
    }
}
