using Microsoft.AspNetCore.Mvc;
using WellRoute.API.Authorization;
using WellRoute.Arquitecture.Auth;
using WellRoute.Arquitecture.Presupuestos;
using WellRoute.Models.Dtos;

namespace WellRoute.API.Controllers
{
	// Viajes y gastos del usuario. El usuario sale del token, nunca de la URL,
	// y el servicio filtra siempre por él: nadie ve ni toca el presupuesto de otra persona.
	[ApiController]
	[Route("api/[controller]")]
	[RequierePermiso("destino.read")]
	public class ViajesController : ControllerBase
	{
		private readonly IPresupuestoService _presupuesto;

		public ViajesController(IPresupuestoService presupuesto)
		{
			_presupuesto = presupuesto;
		}

		[HttpGet]
		public async Task<IActionResult> Listar(CancellationToken ct)
		{
			if (User.ObtenerUsuarioId() is not int usuarioId)
			{
				return Unauthorized();
			}

			return Ok(await _presupuesto.ListarViajesAsync(usuarioId, ct));
		}

		[HttpGet("{id:int}")]
		public async Task<IActionResult> Obtener(int id, CancellationToken ct)
		{
			if (User.ObtenerUsuarioId() is not int usuarioId)
			{
				return Unauthorized();
			}

			return this.ToActionResult(await _presupuesto.ObtenerAsync(usuarioId, id, ct));
		}

		[HttpPost]
		public async Task<IActionResult> Crear([FromBody] GuardarViajeRequest solicitud, CancellationToken ct)
		{
			if (User.ObtenerUsuarioId() is not int usuarioId)
			{
				return Unauthorized();
			}

			return this.ToActionResult(await _presupuesto.CrearViajeAsync(usuarioId, solicitud, ct));
		}

		[HttpPut("{id:int}")]
		public async Task<IActionResult> Actualizar(int id, [FromBody] GuardarViajeRequest solicitud, CancellationToken ct)
		{
			if (User.ObtenerUsuarioId() is not int usuarioId)
			{
				return Unauthorized();
			}

			return this.ToActionResult(await _presupuesto.ActualizarViajeAsync(usuarioId, id, solicitud, ct));
		}

		[HttpDelete("{id:int}")]
		public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
		{
			if (User.ObtenerUsuarioId() is not int usuarioId)
			{
				return Unauthorized();
			}

			return this.ToActionResult(await _presupuesto.EliminarViajeAsync(usuarioId, id, ct));
		}

		[HttpPost("{id:int}/gastos")]
		public async Task<IActionResult> AgregarGasto(int id, [FromBody] GuardarGastoRequest solicitud, CancellationToken ct)
		{
			if (User.ObtenerUsuarioId() is not int usuarioId)
			{
				return Unauthorized();
			}

			return this.ToActionResult(await _presupuesto.AgregarGastoAsync(usuarioId, id, solicitud, ct));
		}

		[HttpPut("{id:int}/gastos/{gastoId:int}")]
		public async Task<IActionResult> ActualizarGasto(
			int id, int gastoId, [FromBody] GuardarGastoRequest solicitud, CancellationToken ct)
		{
			if (User.ObtenerUsuarioId() is not int usuarioId)
			{
				return Unauthorized();
			}

			return this.ToActionResult(await _presupuesto.ActualizarGastoAsync(usuarioId, id, gastoId, solicitud, ct));
		}

		[HttpDelete("{id:int}/gastos/{gastoId:int}")]
		public async Task<IActionResult> EliminarGasto(int id, int gastoId, CancellationToken ct)
		{
			if (User.ObtenerUsuarioId() is not int usuarioId)
			{
				return Unauthorized();
			}

			return this.ToActionResult(await _presupuesto.EliminarGastoAsync(usuarioId, id, gastoId, ct));
		}
	}
}
