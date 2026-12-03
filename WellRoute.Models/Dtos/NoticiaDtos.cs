namespace WellRoute.Models.Dtos;

public sealed class NoticiaDto
{
    public string Titulo { get; init; } = string.Empty;

    public string? Resumen { get; init; }

    public string Url { get; init; } = string.Empty;

    public string? ImagenUrl { get; init; }

    // Medio que publicó la noticia (ej. "The Guardian").
    public string Fuente { get; init; } = string.Empty;

    // API de la que WellRoute obtuvo la noticia (ej. "NewsData.io").
    public string Proveedor { get; init; } = string.Empty;

    public DateTimeOffset? FechaPublicacionUtc { get; init; }
}

public sealed class NoticiasDestinoDto
{
    public List<NoticiaDto> Noticias { get; init; } = new();

    // Proveedores que respondieron bien (aunque no hayan devuelto noticias).
    public List<string> ProveedoresConsultados { get; init; } = new();

    public List<string> ProveedoresNoDisponibles { get; init; } = new();

    // Momento en que WellRoute armó esta respuesta.
    public DateTimeOffset FechaConsultaUtc { get; init; }
}
