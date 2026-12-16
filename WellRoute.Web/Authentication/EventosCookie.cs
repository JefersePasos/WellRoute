using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using WellRoute.Web.Services;

namespace WellRoute.Web.Authentication;

public sealed class EventosCookie(
    AuthApiClient api) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(
        CookieValidatePrincipalContext context)
    {
        // Lee el token del ticket actual.
        // No llama GetTokenAsync dentro de la validación de la cookie.
        var token = context.Properties.GetTokenValue("access_token");

        var idCookieTexto = context.Principal?
            .FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!string.IsNullOrWhiteSpace(token) &&
            int.TryParse(idCookieTexto, out var idCookie))
        {
            try
            {
                // /api/auth/me ejecutará también la nueva validación del JWT.
                var perfil = await api.ObtenerPerfilAsync(
                    token,
                    context.HttpContext.RequestAborted);

                if (perfil?.UsuarioId == idCookie &&
                    !perfil.DebeCambiarContrasena)
                {
                    var rolesCookie = context.Principal!
                        .FindAll(ClaimTypes.Role)
                        .Select(c => c.Value)
                        .ToHashSet(StringComparer.Ordinal);

                    if (rolesCookie.SetEquals(
                        perfil.Roles ?? Array.Empty<string>()))
                    {
                        return;
                    }
                }
            }
            catch (Exception ex) when (
                !context.HttpContext.RequestAborted.IsCancellationRequested &&
                (ex is HttpRequestException or
                       JsonException or
                       OperationCanceledException))
            {
                // Si no se pudo comprobar la sesión, no se mantiene
                // una identidad autenticada en esta solicitud.
            }
        }

        context.RejectPrincipal();

        await context.HttpContext.SignOutAsync(context.Scheme.Name);
    }
}
