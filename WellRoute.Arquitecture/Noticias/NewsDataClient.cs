using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WellRoute.Models.Dtos;

namespace WellRoute.Arquitecture.Noticias;

public sealed class NewsDataClient(
    HttpClient http,
    IMemoryCache cache,
    IOptions<NewsDataOptions> opciones,
    ILogger<NewsDataClient> logger) : INoticiaProveedor
{
    public string Nombre => "NewsData.io";

    public async Task<ConsultaNoticias> BuscarAsync(
        string consulta,
        CancellationToken ct)
    {
        var configuracion = opciones.Value;

        // La ausencia de esta clave no debe impedir que arranque WellRoute.
        if (string.IsNullOrWhiteSpace(configuracion.ApiKey))
        {
            logger.LogWarning(
                "Configura NewsData:ApiKey con una clave propia.");

            return new ConsultaNoticias(EstadoConsultaNoticias.NoDisponible);
        }

        var claveCache =
            $"noticias:newsdata:{NoticiasTexto.Normalizar(consulta)}";

        if (cache.TryGetValue<IReadOnlyList<NoticiaDto>>(
                claveCache,
                out var guardadas) &&
            guardadas is not null)
        {
            return new ConsultaNoticias(
                EstadoConsultaNoticias.Exitoso,
                guardadas);
        }

        try
        {
            var maximo = Math.Clamp(configuracion.MaximoNoticias, 1, 10);

            var ruta = new StringBuilder("api/2/news?apikey=")
                .Append(Uri.EscapeDataString(configuracion.ApiKey.Trim()))
                .Append("&q=")
                .Append(Uri.EscapeDataString(consulta));

            if (!string.IsNullOrWhiteSpace(configuracion.Idiomas))
            {
                ruta.Append("&language=")
                    .Append(Uri.EscapeDataString(configuracion.Idiomas.Trim()));
            }

            using var respuesta = await http.GetAsync(ruta.ToString(), ct);

            if (!respuesta.IsSuccessStatusCode)
            {
                // Registramos solo el estado: la URL lleva la clave.
                logger.LogWarning(
                    "NewsData.io respondió HTTP {Estado}.",
                    (int)respuesta.StatusCode);

                return new ConsultaNoticias(
                    EstadoConsultaNoticias.NoDisponible);
            }

            await using var flujo =
                await respuesta.Content.ReadAsStreamAsync(ct);

            using var documento = await JsonDocument.ParseAsync(
                flujo,
                cancellationToken: ct);

            IReadOnlyList<NoticiaDto> noticias =
                Convertir(documento.RootElement, maximo);

            var minutos = Math.Clamp(configuracion.CacheMinutos, 1, 1440);

            cache.Set<IReadOnlyList<NoticiaDto>>(
                claveCache,
                noticias,
                TimeSpan.FromMinutes(minutos));

            return new ConsultaNoticias(
                EstadoConsultaNoticias.Exitoso,
                noticias);
        }
        catch (OperationCanceledException)
            when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(
                "Se agotó el tiempo de espera de NewsData.io.");

            return new ConsultaNoticias(EstadoConsultaNoticias.NoDisponible);
        }
        catch (Exception ex)
            when (ex is HttpRequestException
                or JsonException
                or IOException)
        {
            logger.LogWarning(
                ex,
                "No se pudieron obtener noticias de NewsData.io.");

            return new ConsultaNoticias(EstadoConsultaNoticias.NoDisponible);
        }
    }

    // Lee tanto el formato v1 (link, pubDate, image_url, source_name)
    // como el v2 (url, publishedAt, media.image_url, source.name).
    private List<NoticiaDto> Convertir(JsonElement raiz, int maximo)
    {
        if (raiz.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("NewsData.io no devolvió un objeto JSON.");
        }

        var estado = NoticiasTexto.LeerTexto(raiz, "status");

        if (string.Equals(estado, "error", StringComparison.OrdinalIgnoreCase))
        {
            throw new JsonException("NewsData.io respondió con status 'error'.");
        }

        if (!raiz.TryGetProperty("results", out var resultados) ||
            resultados.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("NewsData.io no devolvió results.");
        }

        var noticias = new List<NoticiaDto>();

        foreach (var item in resultados.EnumerateArray())
        {
            if (noticias.Count >= maximo)
            {
                break;
            }

            var titulo = NoticiasTexto.Limpiar(
                NoticiasTexto.LeerTexto(item, "title"),
                200);

            var url = NoticiasTexto.ObtenerUrlHttps(
                NoticiasTexto.LeerTexto(item, "link") ??
                NoticiasTexto.LeerTexto(item, "url"));

            // Sin título o sin enlace seguro, la noticia no sirve.
            if (titulo is null || url is null)
            {
                continue;
            }

            var imagen = NoticiasTexto.ObtenerUrlHttps(
                NoticiasTexto.LeerTexto(item, "image_url") ??
                NoticiasTexto.LeerTexto(item, "media", "image_url") ??
                NoticiasTexto.LeerTexto(item, "media", "imageUrl"));

            var fuente =
                NoticiasTexto.LeerTexto(item, "source_name") ??
                NoticiasTexto.LeerTexto(item, "source", "name") ??
                NoticiasTexto.LeerTexto(item, "source_id");

            var fecha = NoticiasTexto.LeerFecha(
                NoticiasTexto.LeerTexto(item, "pubDate") ??
                NoticiasTexto.LeerTexto(item, "publishedAt"));

            noticias.Add(new NoticiaDto
            {
                Titulo = titulo,
                Resumen = NoticiasTexto.Limpiar(
                    NoticiasTexto.LeerTexto(item, "description"),
                    240),
                Url = url,
                ImagenUrl = imagen,
                Fuente = NoticiasTexto.Limpiar(fuente, 80) ?? Nombre,
                Proveedor = Nombre,
                FechaPublicacionUtc = fecha
            });
        }

        return noticias;
    }
}
