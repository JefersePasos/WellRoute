using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WellRoute.Models.Dtos;

namespace WellRoute.Arquitecture.Externas;

public interface IVideosService
{
    // Videos del destino. Null si falta la llave o el proveedor falla; lista vacía si no hay resultados.
    Task<List<VideoDestinoDto>?> BuscarAsync(string consulta, CancellationToken ct);
}

// Videos con YouTube Data API v3 (cuota gratuita diaria, con llave).
// Cada búsqueda consume 100 de las 10.000 unidades diarias, por eso se guarda un día en memoria.
public sealed class VideosService(
    HttpClient http,
    IMemoryCache cache,
    IOptions<YouTubeOptions> opciones,
    ILogger<VideosService> logger) : IVideosService
{
    private const int Cantidad = 3;

    public async Task<List<VideoDestinoDto>?> BuscarAsync(string consulta, CancellationToken ct)
    {
        var llave = opciones.Value.ApiKey;
        if (string.IsNullOrWhiteSpace(llave))
        {
            logger.LogInformation("YouTube no está configurado (falta YouTube:ApiKey en user-secrets)");
            return null;
        }

        var clave = $"videos:{consulta.Trim().ToLowerInvariant()}";

        if (cache.TryGetValue(clave, out List<VideoDestinoDto>? guardados) && guardados is not null)
            return guardados;

        try
        {
            var ruta = "youtube/v3/search?part=snippet&type=video" +
                $"&maxResults={Cantidad}&videoEmbeddable=true&safeSearch=strict&relevanceLanguage=es" +
                $"&q={Uri.EscapeDataString(consulta)}&key={Uri.EscapeDataString(llave)}";

            using var respuesta = await http.GetAsync(ruta, ct);
            if (!respuesta.IsSuccessStatusCode)
            {
                // El cuerpo del error no se registra completo: puede repetir datos de la petición.
                logger.LogWarning(
                    "YouTube respondió {Codigo} al buscar videos de {Consulta}",
                    (int)respuesta.StatusCode, consulta);
                return null;
            }

            var videos = Convertir(await respuesta.Content.ReadAsStringAsync(ct));

            cache.Set(clave, videos, TimeSpan.FromHours(24));
            return videos;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested &&
            (ex is HttpRequestException or TaskCanceledException or JsonException
                or KeyNotFoundException or InvalidOperationException))
        {
            // Se registra solo el tipo de error: el mensaje de HttpRequestException puede incluir la URL con la llave.
            logger.LogWarning("No se pudieron obtener los videos de {Consulta} ({Tipo})", consulta, ex.GetType().Name);
            return null;
        }
    }

    private static List<VideoDestinoDto> Convertir(string json)
    {
        using var documento = JsonDocument.Parse(json);
        var lista = new List<VideoDestinoDto>();

        if (!documento.RootElement.TryGetProperty("items", out var items) ||
            items.ValueKind != JsonValueKind.Array)
            return lista;

        foreach (var item in items.EnumerateArray())
        {
            if (!item.TryGetProperty("id", out var id) ||
                !id.TryGetProperty("videoId", out var videoId) ||
                videoId.GetString() is not { Length: > 0 } idVideo)
                continue;

            if (!item.TryGetProperty("snippet", out var snippet))
                continue;

            var miniatura = snippet.TryGetProperty("thumbnails", out var miniaturas) &&
                            miniaturas.TryGetProperty("medium", out var medium) &&
                            medium.TryGetProperty("url", out var url)
                ? url.GetString()
                : null;

            lista.Add(new VideoDestinoDto
            {
                VideoId = idVideo,
                Titulo = System.Net.WebUtility.HtmlDecode(
                    snippet.TryGetProperty("title", out var titulo) ? titulo.GetString() ?? string.Empty : string.Empty),
                Canal = System.Net.WebUtility.HtmlDecode(
                    snippet.TryGetProperty("channelTitle", out var canal) ? canal.GetString() ?? string.Empty : string.Empty),
                MiniaturaUrl = miniatura
            });
        }

        return lista;
    }
}
