using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WellRoute.Models.Dtos;

namespace WellRoute.Arquitecture.Noticias;

public sealed class GuardianClient(
    HttpClient http,
    IMemoryCache cache,
    IOptions<GuardianOptions> opciones,
    ILogger<GuardianClient> logger) : INoticiaProveedor
{
    public string Nombre => "The Guardian";

    public async Task<ConsultaNoticias> BuscarAsync(
        string consulta,
        CancellationToken ct)
    {
        var configuracion = opciones.Value;

        // La ausencia de esta clave no debe impedir que arranque WellRoute.
        if (string.IsNullOrWhiteSpace(configuracion.ApiKey))
        {
            logger.LogWarning(
                "Configura Guardian:ApiKey con una clave propia.");

            return new ConsultaNoticias(EstadoConsultaNoticias.NoDisponible);
        }

        var claveCache =
            $"noticias:guardian:{NoticiasTexto.Normalizar(consulta)}";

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

            var ruta = new StringBuilder("search?q=")
                .Append(Uri.EscapeDataString(consulta))
                .Append("&api-key=")
                .Append(Uri.EscapeDataString(configuracion.ApiKey.Trim()))
                .Append("&order-by=newest&page-size=")
                .Append(maximo)
                .Append("&show-fields=trailText,thumbnail");

            if (!string.IsNullOrWhiteSpace(configuracion.SeccionContenido))
            {
                ruta.Append("&section=")
                    .Append(Uri.EscapeDataString(
                        configuracion.SeccionContenido.Trim()));
            }

            using var respuesta = await http.GetAsync(ruta.ToString(), ct);

            if (!respuesta.IsSuccessStatusCode)
            {
                // Registramos solo el estado: la URL lleva la clave.
                logger.LogWarning(
                    "The Guardian respondió HTTP {Estado}.",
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
                "Se agotó el tiempo de espera de The Guardian.");

            return new ConsultaNoticias(EstadoConsultaNoticias.NoDisponible);
        }
        catch (Exception ex)
            when (ex is HttpRequestException
                or JsonException
                or IOException)
        {
            logger.LogWarning(
                ex,
                "No se pudieron obtener artículos de The Guardian.");

            return new ConsultaNoticias(EstadoConsultaNoticias.NoDisponible);
        }
    }

    private List<NoticiaDto> Convertir(JsonElement raiz, int maximo)
    {
        if (raiz.ValueKind != JsonValueKind.Object ||
            !raiz.TryGetProperty("response", out var cuerpo) ||
            cuerpo.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("The Guardian no devolvió response.");
        }

        var estado = NoticiasTexto.LeerTexto(cuerpo, "status");

        if (!string.Equals(estado, "ok", StringComparison.OrdinalIgnoreCase))
        {
            throw new JsonException("The Guardian no respondió con status 'ok'.");
        }

        if (!cuerpo.TryGetProperty("results", out var resultados) ||
            resultados.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("The Guardian no devolvió results.");
        }

        var noticias = new List<NoticiaDto>();

        foreach (var item in resultados.EnumerateArray())
        {
            if (noticias.Count >= maximo)
            {
                break;
            }

            var titulo = NoticiasTexto.Limpiar(
                NoticiasTexto.LeerTexto(item, "webTitle"),
                200);

            var url = NoticiasTexto.ObtenerUrlHttps(
                NoticiasTexto.LeerTexto(item, "webUrl"));

            // Sin título o sin enlace seguro, el artículo no sirve.
            if (titulo is null || url is null)
            {
                continue;
            }

            noticias.Add(new NoticiaDto
            {
                Titulo = titulo,
                // trailText puede traer etiquetas HTML: Limpiar las quita.
                Resumen = NoticiasTexto.Limpiar(
                    NoticiasTexto.LeerTexto(item, "fields", "trailText"),
                    240),
                Url = url,
                ImagenUrl = NoticiasTexto.ObtenerUrlHttps(
                    NoticiasTexto.LeerTexto(item, "fields", "thumbnail")),
                Fuente = Nombre,
                Proveedor = Nombre,
                FechaPublicacionUtc = NoticiasTexto.LeerFecha(
                    NoticiasTexto.LeerTexto(item, "webPublicationDate"))
            });
        }

        return noticias;
    }
}
