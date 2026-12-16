using System.ComponentModel.DataAnnotations;

namespace WellRoute.Models.Dtos;

public sealed class PaisMapaDto
{
    public string Codigo { get; init; } = string.Empty;

    public int CodigoNumerico { get; init; }

    public string Nombre { get; init; } = string.Empty;

    public string Continente { get; init; } = string.Empty;

    public double Latitud { get; init; }

    public double Longitud { get; init; }

    public bool Visitado { get; init; }
}

public sealed class ProgresoContinenteDto
{
    public string Nombre { get; init; } = string.Empty;

    public int Total { get; init; }

    public int Visitados { get; init; }

    public decimal Porcentaje { get; init; }
}

public sealed class ResumenMundoDto
{
    public int TotalPaises { get; init; }

    public int Visitados { get; init; }

    public decimal Porcentaje { get; init; }

    public List<PaisMapaDto> Paises { get; init; } = new();

    public List<ProgresoContinenteDto> Continentes { get; init; } = new();
}

public sealed class GuardarVisitaRequest
{
    // Nullable + Required permite distinguir false de un campo ausente.
    [Required(ErrorMessage = "Indica si el país está visitado.")]
    public bool? Visitado { get; init; }
}
