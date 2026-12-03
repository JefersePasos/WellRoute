using Microsoft.AspNetCore.Mvc;
using WellRoute.Arquitecture.Externas;

namespace WellRoute.API.Controllers
{
	// Datos de APIs externas para la ficha de un destino. Son públicos, igual que la ficha.
	[ApiController]
	[Route("api/destinos/{id:int}")]
	public class FichaExternaController : ControllerBase
	{
		private readonly IFichaExternaService _ficha;

		public FichaExternaController(IFichaExternaService ficha)
		{
			_ficha = ficha;
		}

		[HttpGet("clima")]
		public async Task<IActionResult> Clima(int id, CancellationToken ct)
		{
			return this.ToActionResult(await _ficha.ObtenerClimaAsync(id, ct));
		}

		[HttpGet("lugares")]
		public async Task<IActionResult> Lugares(int id, CancellationToken ct)
		{
			return this.ToActionResult(await _ficha.ObtenerLugaresAsync(id, ct));
		}
	}
}
