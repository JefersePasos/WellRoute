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

// Busca las coordenadas de un destino. Orden de intentos (todo gratis y sin llave):
// 1) Open-Meteo con el nombre completo (ciudades y pueblos).
// 2) Wikipedia (monumentos, parques, playas, etc.).
// 3) Open-Meteo con partes del nombre ("Riu Palace Guanacaste" -> "Palace Guanacaste" -> "Guanacaste"),
//    aceptando solo resultados del mismo país, para ubicar al menos la zona de hoteles o lugares sin ficha.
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
            // 1) Nombre completo. Si el país no coincide se acepta igual (comportamiento anterior).
            var ubicacion = await BuscarEnOpenMeteoAsync(nombre, pais, exigirPais: false, ct);

            // 2) Wikipedia.
            ubicacion ??= await BuscarEnWikipediaAsync(nombre, pais, ct);

            // 3) Partes del nombre, quitando palabras del principio.
            if (ubicacion is null)
            {
                var palabras = nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries);

                for (var i = 1; i < palabras.Length && ubicacion is null; i++)
                {
                    var parte = string.Join(' ', palabras[i..]);
                    ubicacion = await BuscarEnOpenMeteoAsync(parte, pais, exigirPais: true, ct);
                }
            }

            if (ubicacion is null)
            {
                logger.LogWarning(
                    "No se encontraron coordenadas para {Nombre} ({Pais}) en Open-Meteo ni en Wikipedia",
                    nombre, pais);
            }

            cache.Set(clave, ubicacion, ubicacion is null ? TimeSpan.FromMinutes(10) : TimeSpan.FromHours(24));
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

    private async Task<UbicacionDto?> BuscarEnOpenMeteoAsync(
        string texto, string pais, bool exigirPais, CancellationToken ct)
    {
        var ruta = $"v1/search?name={Uri.EscapeDataString(texto)}&count=10&language=es&format=json";

        using var respuesta = await http.GetAsync(ruta, ct);
        if (!respuesta.IsSuccessStatusCode)
            return null;

        using var documento = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync(ct));

        if (!documento.RootElement.TryGetProperty("results", out var resultados) ||
            resultados.ValueKind != JsonValueKind.Array ||
            resultados.GetArrayLength() == 0)
        {
            return null;
        }

        // Se prefiere el resultado cuyo país coincide con el del destino.
        JsonElement? elegido = exigirPais ? null : resultados[0];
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

        if (elegido is not { } e)
            return null;

        return new UbicacionDto
        {
            Nombre = e.GetProperty("name").GetString() ?? texto,
            Pais = e.TryGetProperty("country", out var p) ? p.GetString() : null,
            Latitud = e.GetProperty("latitude").GetDouble(),
            Longitud = e.GetProperty("longitude").GetDouble(),
            ZonaHoraria = e.TryGetProperty("timezone", out var z) ? z.GetString() : null
        };
    }

    // Coordenadas del artículo de Wikipedia que mejor coincide con "nombre" (y el país, si ayuda a desambiguar).
    private async Task<UbicacionDto?> BuscarEnWikipediaAsync(string nombre, string pais, CancellationToken ct)
    {
        var consultas = new[] { nombre, $"{nombre} {pais}" };

        foreach (var consulta in consultas)
        {
            var url = "https://es.wikipedia.org/w/api.php?action=query&format=json&formatversion=2" +
                "&generator=search&gsrlimit=1&prop=coordinates&colimit=1" +
                $"&gsrsearch={Uri.EscapeDataString(consulta)}";

            using var respuesta = await http.GetAsync(url, ct);
            if (!respuesta.IsSuccessStatusCode)
            {
                logger.LogWarning("Wikipedia respondió {Codigo} al buscar coordenadas de {Nombre}",
                    (int)respuesta.StatusCode, nombre);
                continue;
            }

            using var doc = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync(ct));

            if (!doc.RootElement.TryGetProperty("query", out var q) ||
                !q.TryGetProperty("pages", out var paginas) ||
                paginas.ValueKind != JsonValueKind.Array)
                continue;

            foreach (var pagina in paginas.EnumerateArray())
            {
                if (pagina.TryGetProperty("coordinates", out var coords) &&
                    coords.ValueKind == JsonValueKind.Array &&
                    coords.GetArrayLength() > 0)
                {
                    var c = coords[0];
                    return new UbicacionDto
                    {
                        Nombre = pagina.TryGetProperty("title", out var t) ? t.GetString() ?? nombre : nombre,
                        Pais = pais,
                        Latitud = c.GetProperty("lat").GetDouble(),
                        Longitud = c.GetProperty("lon").GetDouble(),
                        ZonaHoraria = null
                    };
                }
            }
        }

        return null;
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
