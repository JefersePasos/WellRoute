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

		[HttpGet("cuando-ir")]
		public async Task<IActionResult> CuandoIr(int id, CancellationToken ct)
		{
			return this.ToActionResult(await _ficha.ObtenerCuandoIrAsync(id, ct));
		}

		[HttpGet("feriados")]
		public async Task<IActionResult> Feriados(int id, CancellationToken ct)
		{
			return this.ToActionResult(await _ficha.ObtenerFeriadosAsync(id, ct));
		}

		[HttpGet("sismos")]
		public async Task<IActionResult> Sismos(int id, CancellationToken ct)
		{
			return this.ToActionResult(await _ficha.ObtenerSismosAsync(id, ct));
		}

		[HttpGet("emblematicos")]
		public async Task<IActionResult> Emblematicos(int id, CancellationToken ct)
		{
			return this.ToActionResult(await _ficha.ObtenerEmblematicosAsync(id, ct));
		}

		[HttpGet("fotos")]
		public async Task<IActionResult> Fotos(int id, CancellationToken ct)
		{
			return this.ToActionResult(await _ficha.ObtenerFotosAsync(id, ct));
		}

		[HttpGet("videos")]
		public async Task<IActionResult> Videos(int id, CancellationToken ct)
		{
			return this.ToActionResult(await _ficha.ObtenerVideosAsync(id, ct));
		}
	}
}
