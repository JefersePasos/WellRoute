using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using WellRoute.Models.Dtos;

namespace WellRoute.Arquitecture.Externas;

public interface IClimaHistoricoService
{
    Task<CuandoIrDto?> ObtenerAsync(UbicacionDto ubicacion, CancellationToken ct);
}

// Promedios de clima por mes de los últimos 5 años completos, con Open-Meteo Archive
// (gratis para uso no comercial, sin llave). Datos: Open-Meteo.com, licencia CC BY 4.0.
public sealed class ClimaHistoricoService(
    HttpClient http,
    IMemoryCache cache,
    ILogger<ClimaHistoricoService> logger) : IClimaHistoricoService
{
    private const int Anios = 5;

    private static readonly string[] NombresMes =
    {
        "Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio",
        "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre"
    };

    public async Task<CuandoIrDto?> ObtenerAsync(UbicacionDto ubicacion, CancellationToken ct)
    {
        var hasta = DateTime.UtcNow.Year - 1;
        var desde = hasta - Anios + 1;

        var clave = $"archivo:{Formato(ubicacion.Latitud)}:{Formato(ubicacion.Longitud)}:{hasta}";

        if (cache.TryGetValue(clave, out CuandoIrDto? guardado) && guardado is not null)
            return guardado;

        try
        {
            var ruta = "v1/archive" +
                $"?latitude={Formato(ubicacion.Latitud)}&longitude={Formato(ubicacion.Longitud)}" +
                $"&start_date={desde}-01-01&end_date={hasta}-12-31" +
                "&daily=temperature_2m_max,temperature_2m_min,precipitation_sum&timezone=auto";

            using var respuesta = await http.GetAsync(ruta, ct);
            if (!respuesta.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Open-Meteo Archive respondió {Codigo} al pedir el historial de {Lugar}",
                    (int)respuesta.StatusCode, ubicacion.Nombre);
                return null;
            }

            var datos = Convertir(await respuesta.Content.ReadAsStringAsync(ct), ubicacion, desde, hasta);
            if (datos is null)
                return null;

            cache.Set(clave, datos, TimeSpan.FromDays(7));
            return datos;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested &&
            (ex is HttpRequestException or TaskCanceledException or JsonException
                or KeyNotFoundException or InvalidOperationException or FormatException))
        {
            logger.LogWarning(ex, "No se pudo obtener el clima histórico de {Lugar}", ubicacion.Nombre);
            return null;
        }
    }

    private static CuandoIrDto? Convertir(string json, UbicacionDto ubicacion, int desde, int hasta)
    {
        using var documento = JsonDocument.Parse(json);

        var diario = documento.RootElement.GetProperty("daily");
        var fechas = diario.GetProperty("time");
        var maximas = diario.GetProperty("temperature_2m_max");
        var minimas = diario.GetProperty("temperature_2m_min");
        var lluvia = diario.GetProperty("precipitation_sum");

        var sumaMax = new double[12];
        var cuentaMax = new int[12];
        var sumaMin = new double[12];
        var cuentaMin = new int[12];
        var sumaLluvia = new double[12];
        var cuentaLluvia = new int[12];

        for (var i = 0; i < fechas.GetArrayLength(); i++)
        {
            var texto = fechas[i].GetString();
            if (texto is null || texto.Length < 7 ||
                !int.TryParse(texto.AsSpan(5, 2), NumberStyles.Integer, CultureInfo.InvariantCulture, out var mes) ||
                mes is < 1 or > 12)
            {
                continue;
            }

            var m = mes - 1;

            if (Numero(maximas, i) is double max) { sumaMax[m] += max; cuentaMax[m]++; }
            if (Numero(minimas, i) is double min) { sumaMin[m] += min; cuentaMin[m]++; }
            if (Numero(lluvia, i) is double mm) { sumaLluvia[m] += mm; cuentaLluvia[m]++; }
        }

        var anios = hasta - desde + 1;
        var meses = new List<ClimaMesDto>();

        for (var m = 0; m < 12; m++)
        {
            meses.Add(new ClimaMesDto
            {
                Mes = m + 1,
                Nombre = NombresMes[m],
                Maxima = cuentaMax[m] == 0 ? null : Math.Round(sumaMax[m] / cuentaMax[m], 1),
                Minima = cuentaMin[m] == 0 ? null : Math.Round(sumaMin[m] / cuentaMin[m], 1),
                // Lluvia total del mes, promediada entre los años consultados.
                LluviaMm = cuentaLluvia[m] == 0 ? null : Math.Round(sumaLluvia[m] / anios, 0)
            });
        }

        if (meses.All(x => x.Maxima is null))
            return null;

        return new CuandoIrDto
        {
            Lugar = ubicacion.Nombre,
            AnioDesde = desde,
            AnioHasta = hasta,
            Meses = meses,
            MejoresMeses = ElegirMejoresMeses(meses)
        };
    }

    // Criterio orientativo: temperaturas máximas cerca de 24 °C y poca lluvia.
    private static List<int> ElegirMejoresMeses(List<ClimaMesDto> meses) =>
        meses
            .Where(m => m.Maxima is not null)
            .OrderBy(m => Math.Abs(m.Maxima!.Value - 24d) + (m.LluviaMm ?? 0d) / 15d)
            .Take(3)
            .Select(m => m.Mes)
            .OrderBy(m => m)
            .ToList();

    private static double? Numero(JsonElement arreglo, int indice)
    {
        if (indice >= arreglo.GetArrayLength())
            return null;

        var valor = arreglo[indice];
        return valor.ValueKind == JsonValueKind.Number ? valor.GetDouble() : null;
    }

    private static string Formato(double valor) =>
        Math.Round(valor, 2).ToString("0.##", CultureInfo.InvariantCulture);
}
