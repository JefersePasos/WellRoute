using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WellRoute.Models.Dtos;

namespace WellRoute.Arquitecture.Externas;

public interface IFotosService
{
    // Fotos del destino. Null si falta la llave o el proveedor falla; lista vacía si no hay resultados.
    Task<List<FotoDestinoDto>?> BuscarAsync(string consulta, CancellationToken ct);
}

// Fotos con Unsplash (gratis, con llave). Sus condiciones piden mostrar al autor y enlazar
// a su perfil y a Unsplash con los parámetros utm, cosa que hace la ficha.
public sealed class FotosService(
    HttpClient http,
    IMemoryCache cache,
    IOptions<UnsplashOptions> opciones,
    ILogger<FotosService> logger) : IFotosService
{
    private const string Utm = "utm_source=WellRoute&utm_medium=referral";
    private const int Cantidad = 6;

    public async Task<List<FotoDestinoDto>?> BuscarAsync(string consulta, CancellationToken ct)
    {
        var llave = opciones.Value.AccessKey;
        if (string.IsNullOrWhiteSpace(llave))
        {
            logger.LogInformation("Unsplash no está configurado (falta Unsplash:AccessKey en user-secrets)");
            return null;
        }

        var clave = $"fotos:{consulta.Trim().ToLowerInvariant()}";

        if (cache.TryGetValue(clave, out List<FotoDestinoDto>? guardadas) && guardadas is not null)
            return guardadas;

        try
        {
            var ruta = $"search/photos?query={Uri.EscapeDataString(consulta)}" +
                $"&per_page={Cantidad}&orientation=landscape&content_filter=high";

            using var solicitud = new HttpRequestMessage(HttpMethod.Get, ruta);
            solicitud.Headers.TryAddWithoutValidation("Authorization", $"Client-ID {llave}");
            solicitud.Headers.TryAddWithoutValidation("Accept-Version", "v1");

            using var respuesta = await http.SendAsync(solicitud, ct);
            if (!respuesta.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Unsplash respondió {Codigo} al buscar fotos de {Consulta}",
                    (int)respuesta.StatusCode, consulta);
                return null;
            }

            var fotos = Convertir(await respuesta.Content.ReadAsStringAsync(ct));

            // Las fotos no cambian a menudo; así se cuida el límite gratuito de peticiones por hora.
            cache.Set(clave, fotos, TimeSpan.FromHours(24));
            return fotos;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested &&
            (ex is HttpRequestException or TaskCanceledException or JsonException
                or KeyNotFoundException or InvalidOperationException))
        {
            logger.LogWarning(ex, "No se pudieron obtener las fotos de {Consulta}", consulta);
            return null;
        }
    }

    private static List<FotoDestinoDto> Convertir(string json)
    {
        using var documento = JsonDocument.Parse(json);
        var lista = new List<FotoDestinoDto>();

        if (!documento.RootElement.TryGetProperty("results", out var resultados) ||
            resultados.ValueKind != JsonValueKind.Array)
            return lista;

        foreach (var foto in resultados.EnumerateArray())
        {
            var id = Texto(foto, "id");
            var urls = foto.TryGetProperty("urls", out var u) ? u : default;
            var usuario = foto.TryGetProperty("user", out var us) ? us : default;

            var pequena = urls.ValueKind == JsonValueKind.Object ? Texto(urls, "small") : null;
            var grande = urls.ValueKind == JsonValueKind.Object ? Texto(urls, "regular") : null;
            var autor = usuario.ValueKind == JsonValueKind.Object ? Texto(usuario, "name") : null;

            if (id is null || pequena is null || grande is null || autor is null)
                continue;

            var autorUrl = usuario.TryGetProperty("links", out var enlacesUsuario) ? Texto(enlacesUsuario, "html") : null;
            var paginaUrl = foto.TryGetProperty("links", out var enlaces) ? Texto(enlaces, "html") : null;

            lista.Add(new FotoDestinoDto
            {
                Id = id,
                Descripcion = Texto(foto, "alt_description") ?? Texto(foto, "description"),
                UrlPequena = pequena,
                UrlGrande = grande,
                Autor = autor,
                AutorUrl = ConUtm(autorUrl ?? "https://unsplash.com/"),
                PaginaUrl = ConUtm(paginaUrl ?? "https://unsplash.com/")
            });
        }

        return lista;
    }

    private static string? Texto(JsonElement elemento, string propiedad) =>
        elemento.TryGetProperty(propiedad, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()
            : null;

    private static string ConUtm(string url) =>
        url.Contains('?', StringComparison.Ordinal) ? $"{url}&{Utm}" : $"{url}?{Utm}";
}
