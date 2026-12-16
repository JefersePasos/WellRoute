using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using WellRoute.Models.Dtos;

namespace WellRoute.Arquitecture.Externas;

public interface ILugaresService
{
    Task<List<LugarDto>?> BuscarCercanosAsync(UbicacionDto ubicacion, CancellationToken ct);
}

// Lugares de interés cerca del destino: artículos de Wikipedia que tienen coordenadas (gratis, sin llave).
// Contenido: Wikipedia, licencia CC BY-SA (se cita la fuente en la ficha).
public sealed class LugaresService(
    HttpClient http,
    IMemoryCache cache,
    ILogger<LugaresService> logger) : ILugaresService
{
    private const string HostMiniaturas = "upload.wikimedia.org";

    public async Task<List<LugarDto>?> BuscarCercanosAsync(UbicacionDto ubicacion, CancellationToken ct)
    {
        var clave = $"lugares:{Formato(ubicacion.Latitud)}:{Formato(ubicacion.Longitud)}";

        if (cache.TryGetValue(clave, out List<LugarDto>? guardados) && guardados is not null)
            return guardados;

        try
        {
            var ruta = "w/api.php?action=query&format=json&formatversion=2" +
                "&generator=geosearch" +
                $"&ggscoord={Formato(ubicacion.Latitud)}%7C{Formato(ubicacion.Longitud)}" +
                "&ggsradius=10000&ggslimit=20" +
                "&prop=pageimages%7Cdescription&piprop=thumbnail&pithumbsize=400";

            using var respuesta = await http.GetAsync(ruta, ct);
            if (!respuesta.IsSuccessStatusCode)
            {
                // Queda en la consola de la API para saber por qué falló (por ejemplo 403 si Wikipedia rechaza el User-Agent).
                var cuerpoError = await respuesta.Content.ReadAsStringAsync(ct);
                logger.LogWarning(
                    "Wikipedia respondió {Codigo} al buscar lugares cerca de {Lugar}. Detalle: {Detalle}",
                    (int)respuesta.StatusCode, ubicacion.Nombre,
                    cuerpoError.Length > 300 ? cuerpoError[..300] : cuerpoError);
                return null;
            }

            var contenido = await respuesta.Content.ReadAsStringAsync(ct);

            // Wikipedia a veces responde 200 con un objeto "error" dentro del JSON.
            if (contenido.Contains("\"error\"", StringComparison.Ordinal))
            {
                logger.LogWarning(
                    "Wikipedia devolvió un error en el JSON para {Lugar}: {Detalle}",
                    ubicacion.Nombre,
                    contenido.Length > 300 ? contenido[..300] : contenido);
                return null;
            }

            var lugares = Convertir(contenido);

            cache.Set(clave, lugares, TimeSpan.FromHours(6));
            return lugares;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested &&
            (ex is HttpRequestException or TaskCanceledException or JsonException
                or KeyNotFoundException or InvalidOperationException))
        {
            logger.LogWarning(ex, "No se pudieron buscar lugares cerca de {Lugar}", ubicacion.Nombre);
            return null;
        }
    }

    private static List<LugarDto> Convertir(string json)
    {
        using var documento = JsonDocument.Parse(json);

        // Si no hay artículos cerca, Wikipedia no incluye la sección "query".
        if (!documento.RootElement.TryGetProperty("query", out var consulta) ||
            !consulta.TryGetProperty("pages", out var paginas) ||
            paginas.ValueKind != JsonValueKind.Array)
        {
            return new List<LugarDto>();
        }

        var encontrados = new List<(int Orden, LugarDto Lugar)>();

        foreach (var pagina in paginas.EnumerateArray())
        {
            if (!pagina.TryGetProperty("title", out var titulo) ||
                !pagina.TryGetProperty("pageid", out var id))
                continue;

            string? miniatura = null;
            if (pagina.TryGetProperty("thumbnail", out var imagen) &&
                imagen.TryGetProperty("source", out var fuente))
            {
                var url = fuente.GetString();

                // Solo se aceptan imágenes de los servidores de Wikimedia.
                if (Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                    uri.Scheme == Uri.UriSchemeHttps && uri.Host == HostMiniaturas)
                {
                    miniatura = url;
                }
            }

            var orden = pagina.TryGetProperty("index", out var indice) && indice.TryGetInt32(out var n) ? n : int.MaxValue;

            encontrados.Add((orden, new LugarDto
            {
                Titulo = titulo.GetString() ?? string.Empty,
                Descripcion = pagina.TryGetProperty("description", out var descripcion) ? descripcion.GetString() : null,
                MiniaturaUrl = miniatura,
                Url = $"https://es.wikipedia.org/?curid={id.GetInt64()}"
            }));
        }

        // Primero los que tienen foto (suelen ser los más conocidos) y, entre ellos, los más cercanos.
        return encontrados
            .OrderBy(x => x.Lugar.MiniaturaUrl is null ? 1 : 0)
            .ThenBy(x => x.Orden)
            .Select(x => x.Lugar)
            .Take(8)
            .ToList();
    }

    private static string Formato(double valor) =>
        valor.ToString("0.####", CultureInfo.InvariantCulture);
}
