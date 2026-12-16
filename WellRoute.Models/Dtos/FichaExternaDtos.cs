namespace WellRoute.Models.Dtos;

// Dónde queda un destino (se obtiene al buscar el nombre en Open-Meteo).
public sealed class UbicacionDto
{
    public string Nombre { get; init; } = string.Empty;
    public string? Pais { get; init; }
    public double Latitud { get; init; }
    public double Longitud { get; init; }
    public string? ZonaHoraria { get; init; }
}

public sealed class ClimaDto
{
    public string Lugar { get; init; } = string.Empty;
    public ClimaActualDto Actual { get; init; } = new();
    public List<ClimaDiaDto> Pronostico { get; init; } = new();
}

public sealed class ClimaActualDto
{
    public double? Temperatura { get; init; }
    public double? SensacionTermica { get; init; }
    public double? Humedad { get; init; }
    public double? VientoKmH { get; init; }
    public string Descripcion { get; init; } = string.Empty;
}

public sealed class ClimaDiaDto
{
    public DateOnly Fecha { get; init; }
    public double? Maxima { get; init; }
    public double? Minima { get; init; }
    public double? ProbabilidadLluvia { get; init; }
    public string Descripcion { get; init; } = string.Empty;
}

// Un lugar de interés cercano (artículo de Wikipedia con coordenadas).
public sealed class LugarDto
{
    public string Titulo { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public string? MiniaturaUrl { get; init; }
    public string Url { get; init; } = string.Empty;
}
