using System.ComponentModel.DataAnnotations;

namespace WellRoute.Models.Dtos;

// Categorías y estados válidos para un gasto (coinciden con los de la pantalla).
public static class CategoriasGasto
{
    public static readonly string[] Todas = { "Vuelos", "Alojamiento", "Entradas", "Comida", "Transporte", "Otros" };
}

public static class EstadosGasto
{
    public const string Pagado = "Pagado";
    public const string Reservado = "Reservado";
    public const string Estimado = "Estimado";

    public static readonly string[] Todos = { Pagado, Reservado, Estimado };
}

// Monedas que ofrece el selector. Frankfurter las convierte entre sí.
public static class MonedasPresupuesto
{
    public static readonly string[] Soportadas =
        { "USD", "EUR", "HNL", "GBP", "MXN", "CAD", "JPY", "CHF", "COP", "BRL" };
}

public sealed class ViajeListaDto
{
    public int ViajeID { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string Moneda { get; init; } = string.Empty;
    public DateOnly? FechaInicio { get; init; }
    public DateOnly? FechaFin { get; init; }
}

public sealed class GastoDto
{
    public int GastoID { get; init; }
    public string Concepto { get; init; } = string.Empty;
    public string? Detalle { get; init; }
    public string Categoria { get; init; } = string.Empty;
    public decimal Monto { get; init; }
    public string Moneda { get; init; } = string.Empty;
    public string Estado { get; init; } = string.Empty;
    public decimal? Deposito { get; init; }

    // Equivalentes en la moneda del viaje. Son null si no se pudo convertir.
    public decimal? MontoConvertido { get; init; }
    public decimal? PagadoConvertido { get; init; }
}

public sealed class DistribucionCategoriaDto
{
    public string Categoria { get; init; } = string.Empty;
    public decimal Monto { get; init; }
    public decimal Porcentaje { get; init; }
}

public sealed class PresupuestoDto
{
    public int ViajeID { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public int? DestinoID { get; init; }
    public string? DestinoNombre { get; init; }
    public DateOnly? FechaInicio { get; init; }
    public DateOnly? FechaFin { get; init; }
    public int Personas { get; init; }
    public string Moneda { get; init; } = string.Empty;
    public decimal PresupuestoMaximo { get; init; }

    public decimal Total { get; init; }
    public decimal Pagado { get; init; }
    public decimal Restante { get; init; }

    // False si algún gasto quedó fuera de los totales por no poder convertirlo.
    public bool ConversionCompleta { get; init; } = true;

    public List<GastoDto> Gastos { get; init; } = new();
    public List<DistribucionCategoriaDto> Distribucion { get; init; } = new();
}

public sealed class GuardarViajeRequest
{
    [Required(ErrorMessage = "El nombre del viaje es obligatorio.")]
    [StringLength(150)]
    public string Nombre { get; set; } = string.Empty;

    public int? DestinoID { get; set; }

    public DateOnly? FechaInicio { get; set; }

    public DateOnly? FechaFin { get; set; }

    [Range(1, 50, ErrorMessage = "Las personas deben ser entre 1 y 50.")]
    public int Personas { get; set; } = 1;

    [Required(ErrorMessage = "La moneda es obligatoria.")]
    [StringLength(3, MinimumLength = 3)]
    public string Moneda { get; set; } = "USD";

    [Range(0, 1_000_000_000, ErrorMessage = "El presupuesto máximo no es válido.")]
    public decimal PresupuestoMaximo { get; set; }
}

public sealed class GuardarGastoRequest
{
    [Required(ErrorMessage = "El concepto es obligatorio.")]
    [StringLength(150)]
    public string Concepto { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Detalle { get; set; }

    [Required(ErrorMessage = "La categoría es obligatoria.")]
    [StringLength(30)]
    public string Categoria { get; set; } = string.Empty;

    [Range(0.01, 1_000_000_000, ErrorMessage = "El monto debe ser mayor que cero.")]
    public decimal Monto { get; set; }

    [Required(ErrorMessage = "La moneda es obligatoria.")]
    [StringLength(3, MinimumLength = 3)]
    public string Moneda { get; set; } = "USD";

    [Required(ErrorMessage = "El estado es obligatorio.")]
    [StringLength(20)]
    public string Estado { get; set; } = string.Empty;

    [Range(0, 1_000_000_000, ErrorMessage = "El depósito no es válido.")]
    public decimal? Deposito { get; set; }
}
