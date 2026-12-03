namespace WellRoute.Arquitecture.Noticias;

// Representa la sección Guardian de la configuración.
public sealed class GuardianOptions
{
    public const string Seccion = "Guardian";

    public string BaseUrl { get; set; } = "https://content.guardianapis.com/";

    // Este valor se obtiene de secretos de usuario o variables de entorno.
    public string ApiKey { get; set; } = string.Empty;

    // Sección del periódico donde se busca (ej. "travel"). Vacío = todas.
    public string SeccionContenido { get; set; } = "travel";

    public int MaximoNoticias { get; set; } = 4;

    public int TimeoutSegundos { get; set; } = 6;

    public int CacheMinutos { get; set; } = 120;
}
