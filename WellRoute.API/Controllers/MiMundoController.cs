using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WellRoute.Arquitecture.Auth;
using WellRoute.Arquitecture.MiMundo;
using WellRoute.Models.Dtos;

namespace WellRoute.API.Controllers;

[ApiController]
[Route("api/mimundo")]
[Authorize]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class MiMundoController(
    IMiMundoService servicio) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Obtener(CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not int usuarioId ||
            usuarioId <= 0)
        {
            return Unauthorized();
        }

        return Ok(await servicio.ObtenerAsync(usuarioId, ct));
    }

    [HttpPut("paises/{codigo}")]
    public async Task<IActionResult> Guardar(
        string codigo,
        [FromBody] GuardarVisitaRequest solicitud,
        CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not int usuarioId ||
            usuarioId <= 0)
        {
            return Unauthorized();
        }

        var resultado = await servicio.GuardarAsync(
            usuarioId,
            codigo,
            solicitud.Visitado!.Value,
            ct);

        return this.ToActionResult(resultado);
    }
}