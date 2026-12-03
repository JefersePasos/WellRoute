using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using WellRoute.Models.Dtos;

namespace WellRoute.Arquitecture.Externas;

public interface IClimaService
{
    Task<ClimaDto?> ObtenerAsync(UbicacionDto ubicacion, CancellationToken ct);
}

// Clima actual y pronóstico de 5 días con Open-Meteo (gratis para uso no comercial, sin llave).
// Datos: Open-Meteo.com, licencia CC BY 4.0 (se cita la fuente en la ficha).
public sealed class ClimaService(
    HttpClient http,
    IMemoryCache cache,
    ILogger<ClimaService> logger) : IClimaService
{
    public async Task<ClimaDto?> ObtenerAsync(UbicacionDto ubicacion, CancellationToken ct)
    {
        var clave = $"clima:{Formato(ubicacion.Latitud)}:{Formato(ubicacion.Longitud)}";

        if (cache.TryGetValue(clave, out ClimaDto? guardado) && guardado is not null)
            return guardado;

        try
        {
            var ruta = "v1/forecast" +
                $"?latitude={Formato(ubicacion.Latitud)}&longitude={Formato(ubicacion.Longitud)}" +
                "&current=temperature_2m,apparent_temperature,relative_humidity_2m,weather_code,wind_speed_10m" +
                "&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max" +
                "&timezone=auto&forecast_days=5";

            using var respuesta = await http.GetAsync(ruta, ct);
            if (!respuesta.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Open-Meteo respondió {Codigo} al pedir el clima de {Lugar}",
                    (int)respuesta.StatusCode, ubicacion.Nombre);
                return null;
            }

            var clima = Convertir(await respuesta.Content.ReadAsStringAsync(ct), ubicacion);

            cache.Set(clave, clima, TimeSpan.FromMinutes(30));
            return clima;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested &&
            (ex is HttpRequestException or TaskCanceledException or JsonException
                or KeyNotFoundException or InvalidOperationException or FormatException))
        {
            logger.LogWarning(ex, "No se pudo obtener el clima de {Lugar}", ubicacion.Nombre);
            return null;
        }
    }

    private static ClimaDto Convertir(string json, UbicacionDto ubicacion)
    {
        using var documento = JsonDocument.Parse(json);
        var raiz = documento.RootElement;

        var actual = raiz.GetProperty("current");
        var diario = raiz.GetProperty("daily");

        var fechas = diario.GetProperty("time");
        var codigos = diario.GetProperty("weather_code");
        var maximas = diario.GetProperty("temperature_2m_max");
        var minimas = diario.GetProperty("temperature_2m_min");
        var lluvia = diario.GetProperty("precipitation_probability_max");

        var dias = new List<ClimaDiaDto>();

        for (var i = 0; i < fechas.GetArrayLength(); i++)
        {
            dias.Add(new ClimaDiaDto
            {
                Fecha = DateOnly.Parse(fechas[i].GetString()!, CultureInfo.InvariantCulture),
                Maxima = Numero(maximas, i),
                Minima = Numero(minimas, i),
                ProbabilidadLluvia = Numero(lluvia, i),
                Descripcion = DescribirCodigo((int?)Numero(codigos, i))
            });
        }

        return new ClimaDto
        {
            Lugar = ubicacion.Nombre,
            Actual = new ClimaActualDto
            {
                Temperatura = Numero(actual, "temperature_2m"),
                SensacionTermica = Numero(actual, "apparent_temperature"),
                Humedad = Numero(actual, "relative_humidity_2m"),
                VientoKmH = Numero(actual, "wind_speed_10m"),
                Descripcion = DescribirCodigo((int?)Numero(actual, "weather_code"))
            },
            Pronostico = dias
        };
    }

    private static double? Numero(JsonElement objeto, string propiedad) =>
        objeto.TryGetProperty(propiedad, out var valor) && valor.ValueKind == JsonValueKind.Number
            ? valor.GetDouble()
            : null;

    private static double? Numero(JsonElement arreglo, int indice) =>
        indice < arreglo.GetArrayLength() && arreglo[indice].ValueKind == JsonValueKind.Number
            ? arreglo[indice].GetDouble()
            : null;

    private static string Formato(double valor) =>
        valor.ToString("0.####", CultureInfo.InvariantCulture);

    // Códigos del estándar WMO que devuelve Open-Meteo.
    private static string DescribirCodigo(int? codigo) => codigo switch
    {
        0 => "Despejado",
        1 => "Mayormente despejado",
        2 => "Parcialmente nublado",
        3 => "Nublado",
        45 or 48 => "Niebla",
        51 or 53 or 55 => "Llovizna",
        56 or 57 => "Llovizna helada",
        61 => "Lluvia ligera",
        63 => "Lluvia",
        65 => "Lluvia fuerte",
        66 or 67 => "Lluvia helada",
        71 or 73 or 75 => "Nieve",
        77 => "Granizo fino",
        80 or 81 or 82 => "Chubascos",
        85 or 86 => "Chubascos de nieve",
        95 => "Tormenta",
        96 or 99 => "Tormenta con granizo",
        _ => "Sin datos"
    };
}
