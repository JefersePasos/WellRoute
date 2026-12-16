namespace WellRoute.Arquitecture.Externas;

// Las llaves se guardan con dotnet user-secrets en WellRoute.API, nunca en appsettings ni en el repositorio:
//   dotnet user-secrets set "Unsplash:AccessKey" "VALOR" --project WellRoute.API
//   dotnet user-secrets set "YouTube:ApiKey" "VALOR" --project WellRoute.API
// Si falta una llave, solo esa sección de la ficha queda sin datos.

public sealed class UnsplashOptions
{
    public const string Seccion = "Unsplash";

    public string AccessKey { get; set; } = string.Empty;
}

public sealed class YouTubeOptions
{
    public const string Seccion = "YouTube";

    public string ApiKey { get; set; } = string.Empty;
}
