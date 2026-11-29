using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WellRoute.Models.Dtos;

namespace WellRoute.Arquitecture.Paises;

public sealed class RestCountriesClient(
    HttpClient http,
    IMemoryCache cache,
    IOptions<RestCountriesOptions> opciones,
    ILogger<RestCountriesClient> logger) : IPaisService
{
    private const string Campos =
        "names,codes,capitals,flag,region,subregion,languages,currencies";

    public async Task<ConsultaPais> ObtenerAsync(
        string pais,
        CancellationToken ct)
    {
        var texto = pais.Trim();

        if (texto.Length < 2 || texto.Length > 100)
        {
            return new ConsultaPais(EstadoConsultaPais.NoEncontrado);
        }

        var configuracion = opciones.Value;

        // La ausencia de esta clave no debe impedir que arranque WellRoute.
        if (string.IsNullOrWhiteSpace(configuracion.ApiKey) ||
            configuracion.ApiKey.Trim() == "rc_live_demo")
        {
            logger.LogWarning(
                "Configura RestCountries:ApiKey con una clave propia.");

            return new ConsultaPais(EstadoConsultaPais.NoDisponible);
        }

        var nombreNormalizado = Normalizar(texto);
        var claveCache = $"rest-countries:v5:{nombreNormalizado}";

        if (cache.TryGetValue<PaisInfoDto>(claveCache, out var guardado) &&
            guardado is not null)
        {
            return new ConsultaPais(
                EstadoConsultaPais.Exitoso,
                guardado);
        }

        try
        {
            var ruta = CrearRuta(texto);

            // GetAsync espera también la descarga del cuerpo.
            // El HttpClient tiene un tiempo de espera configurado.
            using var respuesta = await http.GetAsync(ruta, ct);

            if (respuesta.StatusCode == HttpStatusCode.NotFound)
            {
                return new ConsultaPais(EstadoConsultaPais.NoEncontrado);
            }

            if (!respuesta.IsSuccessStatusCode)
            {
                // Registramos el estado, sin registrar la clave ni el cuerpo.
                logger.LogWarning(
                    "REST Countries respondió HTTP {Estado} al consultar {Pais}.",
                    (int)respuesta.StatusCode,
                    texto);

                return new ConsultaPais(EstadoConsultaPais.NoDisponible);
            }

            var contenido =
                await respuesta.Content
                    .ReadFromJsonAsync<RestCountriesResponse>(
                        cancellationToken: ct);

            var paises = contenido?.Data?.Countries;

            if (paises is null)
            {
                throw new JsonException(
                    "REST Countries no devolvió data.objects.");
            }

            // No seleccionamos automáticamente el primer resultado.
            var coincidencias = paises
                .Where(p => Coincide(p, nombreNormalizado))
                .ToList();

            if (coincidencias.Count != 1)
            {
                return new ConsultaPais(EstadoConsultaPais.NoEncontrado);
            }

            var datos = Convertir(coincidencias[0]);

            // Limitamos la caché a un máximo de 24 horas.
            var minutos = Math.Clamp(
                configuracion.CacheMinutos,
                1,
                1440);

            cache.Set(
                claveCache,
                datos,
                TimeSpan.FromMinutes(minutos));

            // Permite reutilizar también el resultado mediante su código ISO.
            cache.Set(
                $"rest-countries:v5:{Normalizar(datos.CodigoIso2)}",
                datos,
                TimeSpan.FromMinutes(minutos));

            return new ConsultaPais(
                EstadoConsultaPais.Exitoso,
                datos);
        }
        catch (OperationCanceledException)
            when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(
                "Se agotó el tiempo de espera de REST Countries para {Pais}.",
                texto);

            return new ConsultaPais(EstadoConsultaPais.NoDisponible);
        }
        catch (Exception ex)
            when (ex is HttpRequestException
                or JsonException
                or IOException)
        {
            logger.LogWarning(
                ex,
                "No se pudo obtener información de REST Countries para {Pais}.",
                texto);

            return new ConsultaPais(EstadoConsultaPais.NoDisponible);
        }
    }

    private static string CrearRuta(string pais)
    {
        var valor = Uri.EscapeDataString(pais);

        // Los códigos se consultan directamente.
        if (pais.All(char.IsAsciiLetter))
        {
            if (pais.Length == 2)
            {
                return
                    $"countries/v5/codes.alpha_2/{valor}" +
                    $"?response_fields={Campos}";
            }

            if (pais.Length == 3)
            {
                return
                    $"countries/v5/codes.alpha_3/{valor}" +
                    $"?response_fields={Campos}";
            }
        }

        // Para nombres completos usamos la búsqueda del proveedor.
        // Después comprobamos exactamente qué país corresponde.
        return
            $"countries/v5?q={valor}" +
            $"&limit=100&response_fields={Campos}";
    }

    private static bool Coincide(
        RestCountry pais,
        string valorNormalizado)
    {
        var nombres = new List<string?>
        {
            pais.Codes?.Alpha2,
            pais.Codes?.Alpha3,
            pais.Names?.Common,
            pais.Names?.Official
        };

        if (pais.Names is not null)
        {
            nombres.AddRange(
                pais.Names.Alternates ?? new List<string>());

            var nativos = pais.Names.Native
                ?? new Dictionary<string, RestCountryTranslatedName>();

            var traducciones = pais.Names.Translations
                ?? new Dictionary<string, RestCountryTranslatedName>();

            foreach (var nombre in nativos.Values.Concat(traducciones.Values))
            {
                nombres.Add(nombre.Common);
                nombres.Add(nombre.Official);
            }
        }

        return nombres.Any(nombre =>
            !string.IsNullOrWhiteSpace(nombre) &&
            Normalizar(nombre) == valorNormalizado);
    }

    private static PaisInfoDto Convertir(RestCountry pais)
    {
        var codigo = pais.Codes?.Alpha2?.Trim().ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(codigo) ||
            codigo.Length != 2 ||
            !codigo.All(char.IsAsciiLetter))
        {
            throw new JsonException(
                "La respuesta no contiene un código ISO válido.");
        }

        var nombre = pais.Names?.Common;

        // Preferimos el nombre en español cuando esté disponible.
        if (pais.Names?.Translations is { } traducciones &&
            traducciones.TryGetValue("spa", out var espanol) &&
            !string.IsNullOrWhiteSpace(espanol.Common))
        {
            nombre = espanol.Common;
        }

        return new PaisInfoDto
        {
            Nombre = string.IsNullOrWhiteSpace(nombre) ? codigo : nombre,
            CodigoIso2 = codigo,
            BanderaUrl = ObtenerUrlHttps(pais.Flag?.UrlPng),

            Capitales = (pais.Capitals ?? new List<RestCountryCapital>())
                .Select(c => c.Name ?? string.Empty)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),

            Idiomas = (pais.Languages ?? new List<RestCountryLanguage>())
                .Select(i => i.Name ?? string.Empty)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),

            Monedas = ConvertirMonedas(pais.Currencies),
            Region = Limpiar(pais.Region),
            Subregion = Limpiar(pais.Subregion),
            FechaConsultaUtc = DateTimeOffset.UtcNow
        };
    }

    private static List<MonedaPaisDto> ConvertirMonedas(JsonElement json)
    {
        var monedas = new List<MonedaPaisDto>();

        if (json.ValueKind == JsonValueKind.Array)
        {
            foreach (var elemento in json.EnumerateArray())
            {
                Agregar(
                    LeerTexto(elemento, "code"),
                    LeerTexto(elemento, "name"),
                    LeerTexto(elemento, "symbol"));
            }
        }
        else if (json.ValueKind == JsonValueKind.Object)
        {
            foreach (var propiedad in json.EnumerateObject())
            {
                Agregar(
                    propiedad.Name,
                    LeerTexto(propiedad.Value, "name"),
                    LeerTexto(propiedad.Value, "symbol"));
            }
        }

        return monedas;

        void Agregar(string? codigo, string? nombre, string? simbolo)
        {
            if (string.IsNullOrWhiteSpace(codigo))
            {
                return;
            }

            monedas.Add(new MonedaPaisDto
            {
                Codigo = codigo,
                Nombre = string.IsNullOrWhiteSpace(nombre) ? codigo : nombre,
                Simbolo = Limpiar(simbolo)
            });
        }
    }

    private static string? LeerTexto(
        JsonElement elemento,
        string propiedad)
    {
        return elemento.ValueKind == JsonValueKind.Object &&
               elemento.TryGetProperty(propiedad, out var valor) &&
               valor.ValueKind == JsonValueKind.String
            ? valor.GetString()
            : null;
    }

    private static string? ObtenerUrlHttps(string? valor)
    {
        return Uri.TryCreate(valor, UriKind.Absolute, out var uri) &&
               uri.Scheme == Uri.UriSchemeHttps
            ? uri.AbsoluteUri
            : null;
    }

    private static string? Limpiar(string? valor)
    {
        return string.IsNullOrWhiteSpace(valor)
            ? null
            : valor.Trim();
    }

    private static string Normalizar(string valor)
    {
        var descompuesto = valor.Trim().Normalize(NormalizationForm.FormD);
        var resultado = new StringBuilder();

        foreach (var caracter in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caracter) !=
                UnicodeCategory.NonSpacingMark)
            {
                resultado.Append(caracter);
            }
        }

        return string.Join(
                " ",
                resultado.ToString().Split(
                    (char[]?)null,
                    StringSplitOptions.RemoveEmptyEntries))
            .ToUpperInvariant();
    }
}