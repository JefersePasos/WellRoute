using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using WellRoute.Models.Dtos;
using WellRoute.Web.Binding;

namespace WellRoute.Web.Models;

// Lo que necesita la pantalla de la bucket list: los datos ya filtrados o un mensaje de error.
public sealed class BucketPaginaViewModel
{
    public BucketListDto? Datos { get; set; }

    public string? Error { get; set; }
}

public sealed class ExperienciaFormViewModel
{
    public int? ExperienciaID { get; set; }

    [Required(ErrorMessage = "El título es obligatorio.")]
    [StringLength(150, ErrorMessage = "Máximo 150 caracteres.")]
    [Display(Name = "¿Qué quieres vivir?")]
    public string Titulo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Elige un país.")]
    [Display(Name = "País")]
    public string CodigoPais { get; set; } = string.Empty;

    [Display(Name = "Destino (opcional)")]
    public int? DestinoID { get; set; }

    [Required(ErrorMessage = "Elige una categoría.")]
    [Display(Name = "Categoría")]
    public string Categoria { get; set; } = string.Empty;

    [ModelBinder(typeof(DecimalInvarianteBinder))]
    [Range(0, 1000000000, ErrorMessage = "El costo estimado no es válido.")]
    [Display(Name = "Costo estimado")]
    public decimal CostoEstimado { get; set; }

    [BindNever]
    [ValidateNever]
    public List<PaisOpcionDto> Paises { get; set; } = new();

    [BindNever]
    [ValidateNever]
    public List<DestinoListaDto> DestinosDisponibles { get; set; } = new();
}

public sealed class AlPresupuestoViewModel
{
    public int ExperienciaID { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Elige un viaje.")]
    [Display(Name = "Viaje")]
    public int ViajeID { get; set; }

    [BindNever]
    [ValidateNever]
    public ExperienciaBucketDto? Experiencia { get; set; }

    [BindNever]
    [ValidateNever]
    public List<ViajeListaDto> Viajes { get; set; } = new();
}
