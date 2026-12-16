using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using WellRoute.Models.Dtos;

namespace WellRoute.Arquitecture.Externas;

public interface ITasasCambioService
{
    // Cuántas unidades de cada moneda equivalen a 1 unidad de la moneda base.
    // Devuelve null si el proveedor no responde; las monedas que no conoce simplemente no aparecen.
    Task<IReadOnlyDictionary<string, decimal>?> ObtenerAsync(string monedaBase, CancellationToken ct);
}

// Tipos de cambio con Frankfurter (gratis y sin llave). Se guardan una hora en memoria por moneda base.
public sealed class FrankfurterClient(
    HttpClient http,
    IMemoryCache cache,
    ILogger<FrankfurterClient> logger) : ITasasCambioService
{
    public async Task<IReadOnlyDictionary<string, decimal>?> ObtenerAsync(string monedaBase, CancellationToken ct)
    {
        var moneda = monedaBase.Trim().ToUpperInvariant();
        var clave = $"tasas:{moneda}";

        if (cache.TryGetValue(clave, out IReadOnlyDictionary<string, decimal>? guardadas) && guardadas is not null)
            return guardadas;

        try
        {
            var destinos = string.Join(",", MonedasPresupuesto.Soportadas.Where(m => m != moneda));
            var ruta = $"v2/rates?base={Uri.EscapeDataString(moneda)}&quotes={destinos}";

            using var respuesta = await http.GetAsync(ruta, ct);
            if (!respuesta.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Frankfurter respondió {Codigo} al pedir las tasas de {Moneda}",
                    (int)respuesta.StatusCode, moneda);
                return null;
            }

            var tasas = Convertir(await respuesta.Content.ReadAsStringAsync(ct));
            if (tasas.Count == 0)
                return null;

            cache.Set(clave, tasas, TimeSpan.FromHours(1));
            return tasas;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested &&
            (ex is HttpRequestException or TaskCanceledException or JsonException
                or InvalidOperationException or FormatException))
        {
            logger.LogWarning(ex, "No se pudieron obtener las tasas de cambio de {Moneda}", moneda);
            return null;
        }
    }

    // La respuesta es un arreglo de { date, base, quote, rate }.
    private static Dictionary<string, decimal> Convertir(string json)
    {
        var tasas = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

        using var documento = JsonDocument.Parse(json);
        if (documento.RootElement.ValueKind != JsonValueKind.Array)
            return tasas;

        foreach (var item in documento.RootElement.EnumerateArray())
        {
            if (!item.TryGetProperty("quote", out var quote) || quote.ValueKind != JsonValueKind.String)
                continue;

            if (!item.TryGetProperty("rate", out var rate) || rate.ValueKind != JsonValueKind.Number)
                continue;

            var codigo = quote.GetString();
            var valor = rate.GetDecimal();

            if (!string.IsNullOrWhiteSpace(codigo) && valor > 0)
                tasas[codigo.ToUpper(CultureInfo.InvariantCulture)] = valor;
        }

        return tasas;
    }
}
