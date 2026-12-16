using System.ComponentModel.DataAnnotations;

namespace WellRoute.Models.Dtos;

public sealed class GoogleLoginRequest
{
    // Token de identidad (JWT) que entrega Google al iniciar sesión.
    [Required(ErrorMessage = "Falta el token de Google.")]
    [StringLength(4096)]
    public string IdToken { get; set; } = string.Empty;
}
