using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using WellRoute.Models.Dtos;

namespace WellRoute.Arquitecture.Externas;

public interface IFeriadosService
{
    // Próximos feriados del país. Lista vacía si el país no está cubierto; null si el proveedor falla.
    Task<List<FeriadoDto>?> ObtenerProximosAsync(string codigoIso2, CancellationToken ct);
}

// Feriados con Nager.Date (gratis y sin llave). Se usa la versión 4 de la API,
// porque la 3 deja de funcionar el 31 de enero de 2027.
public sealed class FeriadosService(
    HttpClient http,
    IMemoryCache cache,
    ILogger<FeriadosService> logger) : IFeriadosService
{
    private const int MaximoFeriados = 6;

    public async Task<List<FeriadoDto>?> ObtenerProximosAsync(string codigoIso2, CancellationToken ct)
    {
        var codigo = codigoIso2.Trim().ToUpperInvariant();
        if (codigo.Length != 2)
            return new List<FeriadoDto>();

        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        var clave = $"feriados:{codigo}:{hoy:yyyyMMdd}";

        if (cache.TryGetValue(clave, out List<FeriadoDto>? guardados) && guardados is not null)
            return guardados;

        try
        {
            var todos = new List<FeriadoDto>();

            // Se piden este año y el siguiente para no quedarse sin feriados en diciembre.
            foreach (var anio in new[] { hoy.Year, hoy.Year + 1 })
            {
                using var respuesta = await http.GetAsync($"api/v4/Holidays/{codigo}/{anio}", ct);

                // País no cubierto por el proveedor: no es una falla.
                if (respuesta.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.NoContent)
                    continue;

                if (!respuesta.IsSuccessStatusCode)
                {
                    logger.LogWarning(
                        "Nager.Date respondió {Codigo} al pedir los feriados de {Pais} {Anio}",
                        (int)respuesta.StatusCode, codigo, anio);
                    return null;
                }

                todos.AddRange(Convertir(await respuesta.Content.ReadAsStringAsync(ct)));

                if (todos.Count(f => f.Fecha >= hoy) >= MaximoFeriados)
                    break;
            }

            var proximos = todos
                .Where(f => f.Fecha >= hoy)
                .OrderBy(f => f.Fecha)
                .Take(MaximoFeriados)
                .ToList();

            cache.Set(clave, proximos, TimeSpan.FromHours(12));
            return proximos;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested &&
            (ex is HttpRequestException or TaskCanceledException or JsonException
                or KeyNotFoundException or InvalidOperationException or FormatException))
        {
            logger.LogWarning(ex, "No se pudieron obtener los feriados de {Pais}", codigo);
            return null;
        }
    }

    // Respuesta: arreglo de { date, name, nationalHoliday, holidayTypes, ... }.
    private static List<FeriadoDto> Convertir(string json)
    {
        var lista = new List<FeriadoDto>();

        using var documento = JsonDocument.Parse(json);
        if (documento.RootElement.ValueKind != JsonValueKind.Array)
            return lista;

        foreach (var item in documento.RootElement.EnumerateArray())
        {
            if (!item.TryGetProperty("date", out var fecha) || fecha.ValueKind != JsonValueKind.String ||
                !DateOnly.TryParse(fecha.GetString(), CultureInfo.InvariantCulture, out var f))
                continue;

            var nombre = item.TryGetProperty("name", out var n) ? n.GetString() : null;
            if (string.IsNullOrWhiteSpace(nombre))
                continue;

            // Solo feriados de todo el país; los regionales confundirían al viajero.
            if (item.TryGetProperty("nationalHoliday", out var nacional) &&
                nacional.ValueKind == JsonValueKind.False)
                continue;

            // Se descartan fechas "observance" (opcionales, sin día libre).
            if (item.TryGetProperty("holidayTypes", out var tipos) && tipos.ValueKind == JsonValueKind.Array &&
                tipos.GetArrayLength() > 0 &&
                !tipos.EnumerateArray().Any(t => t.GetString() is "Public" or "Bank"))
                continue;

            lista.Add(new FeriadoDto { Fecha = f, Nombre = nombre });
        }

        return lista;
    }
}
