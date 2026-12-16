using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using WellRoute.Models.Dtos;

namespace WellRoute.Arquitecture.Externas;

public interface IEmblematicosService
{
    // Sitios Patrimonio de la Humanidad (UNESCO) cerca del destino. Lista vacía si no hay; null si falla.
    Task<List<LugarEmblematicoDto>?> BuscarAsync(UbicacionDto ubicacion, CancellationToken ct);
}

// Lugares emblemáticos con Wikidata (consultas SPARQL, gratis y sin llave, datos CC0).
// Wikimedia pide un User-Agent descriptivo con datos de contacto.
public sealed partial class EmblematicosService(
    HttpClient http,
    IMemoryCache cache,
    ILogger<EmblematicosService> logger) : IEmblematicosService
{
    private const int RadioKm = 150;
    private const int Maximo = 6;

    public async Task<List<LugarEmblematicoDto>?> BuscarAsync(UbicacionDto ubicacion, CancellationToken ct)
    {
        var clave = $"emblematicos:{Formato(ubicacion.Latitud)}:{Formato(ubicacion.Longitud)}";

        if (cache.TryGetValue(clave, out List<LugarEmblematicoDto>? guardados) && guardados is not null)
            return guardados;

        try
        {
            var consulta = ConstruirConsulta(ubicacion);
            var ruta = $"sparql?format=json&query={Uri.EscapeDataString(consulta)}";

            using var solicitud = new HttpRequestMessage(HttpMethod.Get, ruta);
            solicitud.Headers.Accept.ParseAdd("application/sparql-results+json");

            using var respuesta = await http.SendAsync(solicitud, ct);
            if (!respuesta.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Wikidata respondió {Codigo} al buscar lugares emblemáticos de {Lugar}",
                    (int)respuesta.StatusCode, ubicacion.Nombre);
                return null;
            }

            var lugares = Convertir(await respuesta.Content.ReadAsStringAsync(ct), ubicacion);

            cache.Set(clave, lugares, TimeSpan.FromHours(24));
            return lugares;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested &&
            (ex is HttpRequestException or TaskCanceledException or JsonException
                or KeyNotFoundException or InvalidOperationException or FormatException))
        {
            logger.LogWarning(ex, "No se pudieron obtener los lugares emblemáticos de {Lugar}", ubicacion.Nombre);
            return null;
        }
    }

    // Sitios con la designación "Patrimonio de la Humanidad" (Q9259) dentro del radio.
    private static string ConstruirConsulta(UbicacionDto u)
    {
        var lon = u.Longitud.ToString("0.#####", CultureInfo.InvariantCulture);
        var lat = u.Latitud.ToString("0.#####", CultureInfo.InvariantCulture);

        return $$"""
            SELECT ?p ?pLabel ?pDescription ?loc ?img ?art WHERE {
              SERVICE wikibase:around {
                ?p wdt:P625 ?loc .
                bd:serviceParam wikibase:center "Point({{lon}} {{lat}})"^^geo:wktLiteral .
                bd:serviceParam wikibase:radius "{{RadioKm}}" .
              }
              ?p wdt:P1435 wd:Q9259 .
              OPTIONAL { ?p wdt:P18 ?img . }
              OPTIONAL { ?art schema:about ?p ; schema:isPartOf <https://es.wikipedia.org/> . }
              SERVICE wikibase:label { bd:serviceParam wikibase:language "es,en". }
            }
            LIMIT 60
            """;
    }

    private static List<LugarEmblematicoDto> Convertir(string json, UbicacionDto origen)
    {
        using var documento = JsonDocument.Parse(json);

        var enlaces = documento.RootElement.GetProperty("results").GetProperty("bindings");
        var porLugar = new Dictionary<string, LugarEmblematicoDto>(StringComparer.Ordinal);

        foreach (var fila in enlaces.EnumerateArray())
        {
            var uri = Valor(fila, "p");
            var nombre = Valor(fila, "pLabel");

            // Si Wikidata no tiene etiqueta devuelve el identificador (Q123): no sirve para mostrar.
            if (uri is null || string.IsNullOrWhiteSpace(nombre) || IdentificadorWikidata().IsMatch(nombre))
                continue;

            // Un lugar puede salir repetido, una vez por cada imagen.
            if (porLugar.ContainsKey(uri))
                continue;

            var distancia = Distancia(origen, Valor(fila, "loc"));

            porLugar[uri] = new LugarEmblematicoDto
            {
                Nombre = nombre,
                Descripcion = Valor(fila, "pDescription"),
                ImagenUrl = MiniaturaComons(Valor(fila, "img")),
                WikipediaUrl = Valor(fila, "art"),
                WikidataUrl = uri.Replace("http://", "https://", StringComparison.Ordinal),
                DistanciaKm = distancia
            };
        }

        return porLugar.Values
            .OrderBy(l => l.DistanciaKm)
            .Take(Maximo)
            .ToList();
    }

    private static string? Valor(JsonElement fila, string variable) =>
        fila.TryGetProperty(variable, out var v) && v.TryGetProperty("value", out var valor)
            ? valor.GetString()
            : null;

    // La imagen de Wikidata es un enlace de Wikimedia Commons: se pide ya reducida.
    private static string? MiniaturaComons(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return null;

        var https = url.Replace("http://", "https://", StringComparison.Ordinal);
        return https.Contains("Special:FilePath", StringComparison.Ordinal)
            ? $"{https}?width=480"
            : https;
    }

    // "Point(lon lat)" -> distancia en km al destino.
    private static double Distancia(UbicacionDto origen, string? punto)
    {
        if (punto is null)
            return double.MaxValue;

        var coincidencia = PuntoWkt().Match(punto);
        if (!coincidencia.Success ||
            !double.TryParse(coincidencia.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var lon) ||
            !double.TryParse(coincidencia.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat))
        {
            return double.MaxValue;
        }

        return Math.Round(Haversine(origen.Latitud, origen.Longitud, lat, lon), 0);
    }

    private static double Haversine(double lat1, double lon1, double lat2, double lon2)
    {
        const double radioTierraKm = 6371d;
        static double Rad(double grados) => grados * Math.PI / 180d;

        var dLat = Rad(lat2 - lat1);
        var dLon = Rad(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(Rad(lat1)) * Math.Cos(Rad(lat2)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        return radioTierraKm * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    private static string Formato(double valor) =>
        Math.Round(valor, 2).ToString("0.##", CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^Q\d+$")]
    private static partial Regex IdentificadorWikidata();

    [GeneratedRegex(@"Point\(\s*(-?[\d.eE+-]+)\s+(-?[\d.eE+-]+)\s*\)")]
    private static partial Regex PuntoWkt();
}
