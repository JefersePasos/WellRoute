using Google.Apis.Auth;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace WellRoute.Arquitecture.Auth;

// "Continuar con Google". El Client ID se guarda con dotnet user-secrets, en la API y en la Web:
//   dotnet user-secrets set "Google:ClientId" "VALOR.apps.googleusercontent.com" --project WellRoute.API
//   dotnet user-secrets set "Google:ClientId" "VALOR.apps.googleusercontent.com" --project WellRoute.Web
// Si falta, el botón no aparece y el inicio de sesión normal sigue funcionando.
public sealed class GoogleAuthOptions
{
    public const string Seccion = "Google";

    public string ClientId { get; set; } = string.Empty;
}

public sealed record PerfilGoogle(string Email, bool EmailVerificado, string Nombre, string? Foto);

public interface IGoogleTokenValidator
{
    bool Configurado { get; }

    // Comprueba la firma, el emisor, la vigencia y que el token se emitió para esta aplicación.
    // Devuelve null si el token no es válido.
    Task<PerfilGoogle?> ValidarAsync(string idToken, CancellationToken ct);
}

public sealed class GoogleTokenValidator(
    IOptions<GoogleAuthOptions> opciones,
    ILogger<GoogleTokenValidator> logger) : IGoogleTokenValidator
{
    public bool Configurado => !string.IsNullOrWhiteSpace(opciones.Value.ClientId);

    public async Task<PerfilGoogle?> ValidarAsync(string idToken, CancellationToken ct)
    {
        if (!Configurado || string.IsNullOrWhiteSpace(idToken))
            return null;

        try
        {
            var configuracion = new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = new[] { opciones.Value.ClientId }
            };

            var datos = await GoogleJsonWebSignature.ValidateAsync(idToken, configuracion);

            if (string.IsNullOrWhiteSpace(datos.Email))
                return null;

            return new PerfilGoogle(
                datos.Email,
                datos.EmailVerified,
                string.IsNullOrWhiteSpace(datos.Name) ? datos.Email : datos.Name,
                datos.Picture);
        }
        catch (InvalidJwtException ex)
        {
            logger.LogWarning("Se rechazó un token de Google: {Motivo}", ex.Message);
            return null;
        }
    }
}
