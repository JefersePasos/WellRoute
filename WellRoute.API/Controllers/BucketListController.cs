using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WellRoute.Arquitecture.Auth;
using WellRoute.Arquitecture.BucketList;
using WellRoute.Models.Dtos;

namespace WellRoute.API.Controllers;

// Bucket list del usuario. El usuario sale del token, nunca de la URL,
// y el servicio filtra siempre por él.
[ApiController]
[Route("api/bucketlist")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class BucketListController(IBucketListService servicio) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(string? categoria, string? estado, CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not int usuarioId || usuarioId <= 0)
            return Unauthorized();

        return Ok(await servicio.ListarAsync(usuarioId, categoria, estado, ct));
    }

    [HttpGet("paises")]
    public IActionResult ListarPaises() => Ok(servicio.ListarPaises());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Obtener(int id, CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not int usuarioId || usuarioId <= 0)
            return Unauthorized();

        return this.ToActionResult(await servicio.ObtenerAsync(usuarioId, id, ct));
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] GuardarExperienciaRequest solicitud, CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not int usuarioId || usuarioId <= 0)
            return Unauthorized();

        return this.ToActionResult(await servicio.CrearAsync(usuarioId, solicitud, ct));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(
        int id, [FromBody] GuardarExperienciaRequest solicitud, CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not int usuarioId || usuarioId <= 0)
            return Unauthorized();

        return this.ToActionResult(await servicio.ActualizarAsync(usuarioId, id, solicitud, ct));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not int usuarioId || usuarioId <= 0)
            return Unauthorized();

        return this.ToActionResult(await servicio.EliminarAsync(usuarioId, id, ct));
    }

    [HttpPut("{id:int}/cumplida")]
    public async Task<IActionResult> Marcar(
        int id, [FromBody] MarcarCumplidaRequest solicitud, CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not int usuarioId || usuarioId <= 0)
            return Unauthorized();

        return this.ToActionResult(await servicio.MarcarAsync(usuarioId, id, solicitud.Cumplida!.Value, ct));
    }

    [HttpPost("{id:int}/presupuesto")]
    public async Task<IActionResult> AgregarAlPresupuesto(
        int id, [FromBody] AgregarAlPresupuestoRequest solicitud, CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not int usuarioId || usuarioId <= 0)
            return Unauthorized();

        return this.ToActionResult(await servicio.AgregarAlPresupuestoAsync(usuarioId, id, solicitud.ViajeID, ct));
    }
}
