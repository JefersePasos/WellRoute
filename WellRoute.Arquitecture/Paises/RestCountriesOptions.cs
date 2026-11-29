namespace WellRoute.Arquitecture.Paises;

// Representa la sección RestCountries de la configuración.
public sealed class RestCountriesOptions
{
    public const string Seccion = "RestCountries";

    public string BaseUrl { get; set; } =
        "https://api.restcountries.com/";

    // Este valor se obtiene de secretos de usuario o variables de entorno.
    public string ApiKey { get; set; } = string.Empty;

    public int TimeoutSegundos { get; set; } = 6;

    public int CacheMinutos { get; set; } = 360;
}
