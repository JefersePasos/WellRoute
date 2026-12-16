using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using WellRoute.Models.Dtos;
using WellRoute.Web.Binding;

namespace WellRoute.Web.Models;

// Lo que necesita la pantalla: los viajes del usuario y el presupuesto del que está abierto.
public sealed class PresupuestoPaginaViewModel
{
    public List<ViajeListaDto> Viajes { get; set; } = new();

    public PresupuestoDto? Actual { get; set; }
}

public sealed class ViajeFormViewModel
{
    public int? ViajeID { get; set; }

    [Required(ErrorMessage = "El nombre del viaje es obligatorio.")]
    [StringLength(150, ErrorMessage = "Máximo 150 caracteres.")]
    [Display(Name = "Nombre del viaje")]
    public string Nombre { get; set; } = string.Empty;

    [Display(Name = "Destino (opcional)")]
    public int? DestinoID { get; set; }

    public DateOnly? FechaInicio { get; set; }

    public DateOnly? FechaFin { get; set; }

    [Range(1, 50, ErrorMessage = "Las personas deben ser entre 1 y 50.")]
    [Display(Name = "Personas")]
    public int Personas { get; set; } = 1;

    [Required(ErrorMessage = "Elige una moneda.")]
    [Display(Name = "Moneda del viaje")]
    public string Moneda { get; set; } = "USD";

    [ModelBinder(typeof(DecimalInvarianteBinder))]
    [Range(0, 1000000000, ErrorMessage = "El presupuesto máximo no es válido.")]
    [Display(Name = "Presupuesto máximo")]
    public decimal PresupuestoMaximo { get; set; }

    [BindNever]
    [ValidateNever]
    public List<DestinoListaDto> DestinosDisponibles { get; set; } = new();
}

public sealed class GastoFormViewModel
{
    public int? GastoID { get; set; }

    public int ViajeID { get; set; }

    [Required(ErrorMessage = "El concepto es obligatorio.")]
    [StringLength(150, ErrorMessage = "Máximo 150 caracteres.")]
    [Display(Name = "Concepto")]
    public string Concepto { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Máximo 300 caracteres.")]
    [Display(Name = "Detalle (opcional)")]
    public string? Detalle { get; set; }

    [Required(ErrorMessage = "Elige una categoría.")]
    [Display(Name = "Categoría")]
    public string Categoria { get; set; } = string.Empty;

    [Required(ErrorMessage = "Elige un estado.")]
    [Display(Name = "Estado")]
    public string Estado { get; set; } = EstadosGasto.Estimado;

    [ModelBinder(typeof(DecimalInvarianteBinder))]
    [Range(0.01, 1000000000, ErrorMessage = "El monto debe ser mayor que cero.")]
    [Display(Name = "Monto")]
    public decimal Monto { get; set; }

    [Required(ErrorMessage = "Elige una moneda.")]
    [Display(Name = "Moneda")]
    public string Moneda { get; set; } = "USD";

    [ModelBinder(typeof(DecimalInvarianteBinder))]
    [Range(0, 1000000000, ErrorMessage = "El depósito no es válido.")]
    [Display(Name = "Depósito adelantado")]
    public decimal? Deposito { get; set; }
}
