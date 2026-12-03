namespace WellRoute.Models.Dtos;

public sealed class PaisInfoDto
{
    public string Nombre { get; init; } = string.Empty;

    public string CodigoIso2 { get; init; } = string.Empty;

    public string? BanderaUrl { get; init; }

    public List<string> Capitales { get; init; } = new();

    public List<string> Idiomas { get; init; } = new();

    public List<MonedaPaisDto> Monedas { get; init; } = new();

    public string? Region { get; init; }

    public string? Subregion { get; init; }

    // Momento en que WellRoute obtuvo estos datos del proveedor.
    public DateTimeOffset FechaConsultaUtc { get; init; }
}

public sealed class MonedaPaisDto
{
    public string Codigo { get; init; } = string.Empty;

    public string Nombre { get; init; } = string.Empty;

    public string? Simbolo { get; init; }
}
