using System.Text.Json;
using System.Text.Json.Serialization;

namespace WellRoute.Arquitecture.Paises;

// Estas clases se utilizan para interpretar la respuesta del proveedor.
// La API de WellRoute devolverá PaisInfoDto, no estas clases.

public sealed class RestCountriesResponse
{
    [JsonPropertyName("data")]
    public RestCountriesData? Data { get; set; }
}

public sealed class RestCountriesData
{
    [JsonPropertyName("objects")]
    public List<RestCountry>? Countries { get; set; }
}

public sealed class RestCountry
{
    [JsonPropertyName("names")]
    public RestCountryNames? Names { get; set; }

    [JsonPropertyName("codes")]
    public RestCountryCodes? Codes { get; set; }

    [JsonPropertyName("capitals")]
    public List<RestCountryCapital>? Capitals { get; set; }

    [JsonPropertyName("flag")]
    public RestCountryFlag? Flag { get; set; }

    [JsonPropertyName("region")]
    public string? Region { get; set; }

    [JsonPropertyName("subregion")]
    public string? Subregion { get; set; }

    [JsonPropertyName("languages")]
    public List<RestCountryLanguage>? Languages { get; set; }

    // Se lee por separado para admitir una lista de monedas
    // o un objeto cuyas propiedades sean códigos de moneda.
    [JsonPropertyName("currencies")]
    public JsonElement Currencies { get; set; }
}

public sealed class RestCountryNames
{
    [JsonPropertyName("common")]
    public string? Common { get; set; }

    [JsonPropertyName("official")]
    public string? Official { get; set; }

    [JsonPropertyName("alternates")]
    public List<string>? Alternates { get; set; }

    [JsonPropertyName("native")]
    public Dictionary<string, RestCountryTranslatedName>? Native { get; set; }

    [JsonPropertyName("translations")]
    public Dictionary<string, RestCountryTranslatedName>? Translations { get; set; }
}

public sealed class RestCountryTranslatedName
{
    [JsonPropertyName("common")]
    public string? Common { get; set; }

    [JsonPropertyName("official")]
    public string? Official { get; set; }
}

public sealed class RestCountryCodes
{
    [JsonPropertyName("alpha_2")]
    public string? Alpha2 { get; set; }

    [JsonPropertyName("alpha_3")]
    public string? Alpha3 { get; set; }
}

public sealed class RestCountryCapital
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }
}

public sealed class RestCountryFlag
{
    [JsonPropertyName("url_png")]
    public string? UrlPng { get; set; }
}

public sealed class RestCountryLanguage
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }
}
