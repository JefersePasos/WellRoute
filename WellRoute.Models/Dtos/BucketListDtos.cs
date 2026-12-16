using System.ComponentModel.DataAnnotations;

namespace WellRoute.Models.Dtos;

// Categorías de la bucket list (coinciden con los filtros de la pantalla).
public static class CategoriasBucket
{
    public static readonly string[] Todas = { "Aventura", "Naturaleza", "Gastronomía", "Cultura", "Compras" };

    // Categoría del gasto que se crea al pasar la experiencia al presupuesto.
    public static string ComoCategoriaGasto(string categoria) => categoria switch
    {
        "Gastronomía" => "Comida",
        "Compras" => "Otros",
        _ => "Entradas"
    };
}

public static class FiltrosBucket
{
    public const string Todas = "Todas";
    public const string Pendientes = "Pendientes";
    public const string Cumplidas = "Cumplidas";

    public static readonly string[] Estados = { Todas, Pendientes, Cumplidas };
}

// Una sola moneda para toda la bucket list.
public static class MonedaBucket
{
    public const string Codigo = "USD";
}

public sealed class ExperienciaBucketDto
{
    public int ExperienciaID { get; init; }
    public string Titulo { get; init; } = string.Empty;
    public string CodigoPais { get; init; } = string.Empty;
    public string Pais { get; init; } = string.Empty;
    public int? DestinoID { get; init; }
    public string? DestinoNombre { get; init; }
    public string Categoria { get; init; } = string.Empty;
    public decimal Costo { get; init; }
    public bool Cumplida { get; init; }
    public DateTime? FechaCumplida { get; init; }
}

public sealed class BucketListDto
{
    // Ya filtradas por categoría y estado.
    public List<ExperienciaBucketDto> Experiencias { get; init; } = new();

    // Los conteos y "siguiente" son de toda la lista, sin filtros.
    public int Total { get; init; }
    public int Cumplidas { get; init; }
    public string? Siguiente { get; init; }

    public string Categoria { get; init; } = FiltrosBucket.Todas;
    public string Estado { get; init; } = FiltrosBucket.Todas;
}

public sealed class PaisOpcionDto
{
    public string Codigo { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
}

public sealed class GuardarExperienciaRequest
{
    [Required(ErrorMessage = "El título es obligatorio.")]
    [StringLength(150)]
    public string Titulo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Elige un país.")]
    [StringLength(2, MinimumLength = 2)]
    public string CodigoPais { get; set; } = string.Empty;

    public int? DestinoID { get; set; }

    [Required(ErrorMessage = "Elige una categoría.")]
    [StringLength(30)]
    public string Categoria { get; set; } = string.Empty;

    [Range(0, 1_000_000_000, ErrorMessage = "El costo estimado no es válido.")]
    public decimal CostoEstimado { get; set; }
}

public sealed class MarcarCumplidaRequest
{
    // Nullable + Required permite distinguir false de un campo ausente.
    [Required(ErrorMessage = "Indica si la experiencia está cumplida.")]
    public bool? Cumplida { get; init; }
}

public sealed class AgregarAlPresupuestoRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Elige un viaje.")]
    public int ViajeID { get; init; }
}
