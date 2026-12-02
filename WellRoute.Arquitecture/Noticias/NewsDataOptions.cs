namespace WellRoute.Arquitecture.Noticias;

// Representa la sección NewsData de la configuración.
public sealed class NewsDataOptions
{
    public const string Seccion = "NewsData";

    public string BaseUrl { get; set; } = "https://newsdata.io/";

    // Este valor se obtiene de secretos de usuario o variables de entorno.
    public string ApiKey { get; set; } = string.Empty;

    // Idiomas de las noticias, separados por coma. Vacío = todos.
    public string Idiomas { get; set; } = "es,en";

    public int MaximoNoticias { get; set; } = 4;

    public int TimeoutSegundos { get; set; } = 6;

    public int CacheMinutos { get; set; } = 60;
}
