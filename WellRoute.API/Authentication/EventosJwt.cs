using Microsoft.AspNetCore.Authentication.JwtBearer;
using WellRoute.Arquitecture.Auth;

namespace WellRoute.API.Authentication;

public sealed class EventosJwt(
    IValidadorSesion validador) : JwtBearerEvents
{
    public override async Task TokenValidated(
        TokenValidatedContext context)
    {
        if (context.Principal is null ||
            !await validador.EsValidaAsync(
                context.Principal,
                context.HttpContext.RequestAborted))
        {
            context.Fail("La sesión ya no es válida.");
        }
    }
}