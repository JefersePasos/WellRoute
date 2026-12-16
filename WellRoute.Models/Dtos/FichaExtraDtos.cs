namespace WellRoute.Models.Dtos;

// ---------- Cuándo ir (Open-Meteo Archive) ----------

public sealed class ClimaMesDto
{
    public int Mes { get; init; }
    public string Nombre { get; init; } = string.Empty;

    // Promedios de los últimos años, en °C y mm de lluvia al mes.
    public double? Maxima { get; init; }
    public double? Minima { get; init; }
    public double? LluviaMm { get; init; }
}

public sealed class CuandoIrDto
{
    public string Lugar { get; init; } = string.Empty;
    public int AnioDesde { get; init; }
    public int AnioHasta { get; init; }
    public List<ClimaMesDto> Meses { get; init; } = new();

    // Números de mes (1-12) con clima más agradable y poca lluvia.
    public List<int> MejoresMeses { get; init; } = new();
}

// ---------- Feriados (Nager.Date) ----------

public sealed class FeriadoDto
{
    public DateOnly Fecha { get; init; }
    public string Nombre { get; init; } = string.Empty;
}

public sealed class FeriadosDto
{
    public string CodigoPais { get; init; } = string.Empty;
    public string Pais { get; init; } = string.Empty;
    public List<FeriadoDto> Proximos { get; init; } = new();
}

// ---------- Seguridad: sismos (USGS) ----------

public sealed class SismoDto
{
    public double Magnitud { get; init; }
    public string Lugar { get; init; } = string.Empty;
    public DateTimeOffset Fecha { get; init; }
    public string? Url { get; init; }
}

public sealed class SismosDto
{
    public int RadioKm { get; init; }
    public int Dias { get; init; }
    public double MagnitudMinima { get; init; }

    // Cantidad de sismos que cumplen el filtro (el proveedor devuelve hasta 100).
    public int Total { get; init; }
    public double? MayorMagnitud { get; init; }
    public List<SismoDto> Recientes { get; init; } = new();
}

// ---------- Lugares emblemáticos (Wikidata) ----------

public sealed class LugarEmblematicoDto
{
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public string? ImagenUrl { get; init; }
    public string? WikipediaUrl { get; init; }
    public string WikidataUrl { get; init; } = string.Empty;
    public double DistanciaKm { get; init; }
}

// ---------- Fotos (Unsplash) ----------

public sealed class FotoDestinoDto
{
    public string Id { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public string UrlPequena { get; init; } = string.Empty;
    public string UrlGrande { get; init; } = string.Empty;
    public string Autor { get; init; } = string.Empty;
    public string AutorUrl { get; init; } = string.Empty;
    public string PaginaUrl { get; init; } = string.Empty;
}

// ---------- Videos (YouTube) ----------

public sealed class VideoDestinoDto
{
    public string VideoId { get; init; } = string.Empty;
    public string Titulo { get; init; } = string.Empty;
    public string Canal { get; init; } = string.Empty;
    public string? MiniaturaUrl { get; init; }
}
