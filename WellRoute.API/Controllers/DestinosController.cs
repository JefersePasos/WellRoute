using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WellRoute.API.Authorization;
using WellRoute.Arquitecture.Destinos;
using WellRoute.Arquitecture.Noticias;
using WellRoute.Arquitecture.Paises;
using WellRoute.Models.Dtos;

namespace WellRoute.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DestinosController : ControllerBase
    {
        private readonly IDestinoService _destinos;
        private readonly IPaisService _paises;
        private readonly INoticiaService _noticias;

        public DestinosController(
            IDestinoService destinos,
            IPaisService paises,
            INoticiaService noticias)
        {
            _destinos = destinos;
            _paises = paises;
            _noticias = noticias;
        }

        // ---------- Público: portada y ficha ----------

        [HttpGet]
        public async Task<IActionResult> ListarPublicos(
            [FromQuery] string? buscar,
            [FromQuery] string? categoria,
            CancellationToken ct)
        {
            return Ok(
                await _destinos.ListarPublicosAsync(
                    buscar,
                    categoria,
                    ct));
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPublico(
            int id,
            CancellationToken ct)
        {
            return this.ToActionResult(
                await _destinos.ObtenerPublicoAsync(id, ct));
        }

        // Información externa del país de un destino activo.
        [AllowAnonymous]
        [HttpGet("{id:int}/pais")]
        public async Task<IActionResult> ObtenerPais(
            int id,
            CancellationToken ct)
        {
            var destino = await _destinos.ObtenerPublicoAsync(id, ct);

            if (destino.Estado != EstadoOperacion.Exitoso)
            {
                return this.ToActionResult(destino);
            }

            var resultado = await _paises.ObtenerAsync(
                destino.Datos!.Pais,
                ct);

            return resultado.Estado switch
            {
                EstadoConsultaPais.Exitoso =>
                    Ok(resultado.Datos),

                EstadoConsultaPais.NoEncontrado =>
                    NotFound(new
                    {
                        mensaje =
                            "No se identificó un único país con el valor registrado en el destino."
                    }),

                _ => StatusCode(
                    StatusCodes.Status503ServiceUnavailable,
                    new
                    {
                        mensaje =
                            "La información del país no está disponible en este momento."
                    })
            };
        }

        // Noticias recientes y artículos de viaje de un destino activo.
        [AllowAnonymous]
        [HttpGet("{id:int}/noticias")]
        public async Task<IActionResult> ObtenerNoticias(
            int id,
            CancellationToken ct)
        {
            var destino = await _destinos.ObtenerPublicoAsync(id, ct);

            if (destino.Estado != EstadoOperacion.Exitoso)
            {
                return this.ToActionResult(destino);
            }

            var resultado = await _noticias.ObtenerAsync(
                destino.Datos!.Nombre,
                ct);

            return resultado.Estado == EstadoConsultaNoticias.Exitoso
                ? Ok(resultado.Datos)
                : StatusCode(
                    StatusCodes.Status503ServiceUnavailable,
                    new
                    {
                        mensaje =
                            "Las noticias no están disponibles en este momento."
                    });
        }

        // ---------- Gestión: incluye inactivos ----------

        [HttpGet("gestion")]
        [RequierePermiso("destino.update")]
        public async Task<IActionResult> ListarGestion(
            CancellationToken ct)
        {
            return Ok(await _destinos.ListarGestionAsync(ct));
        }

        [HttpGet("gestion/{id:int}")]
        [RequierePermiso("destino.update")]
        public async Task<IActionResult> ObtenerGestion(
            int id,
            CancellationToken ct)
        {
            return this.ToActionResult(
                await _destinos.ObtenerGestionAsync(id, ct));
        }

        [HttpPost]
        [RequierePermiso("destino.create")]
        public async Task<IActionResult> Crear(
            [FromBody] GuardarDestinoRequest solicitud,
            CancellationToken ct)
        {
            var resultado = await _destinos.CrearAsync(solicitud, ct);

            if (resultado.Estado == EstadoOperacion.Exitoso)
            {
                return CreatedAtAction(
                    nameof(ObtenerGestion),
                    new { id = resultado.Datos!.DestinoID },
                    resultado.Datos);
            }

            return this.ToActionResult(resultado);
        }

        [HttpPut("{id:int}")]
        [RequierePermiso("destino.update")]
        public async Task<IActionResult> Actualizar(
            int id,
            [FromBody] GuardarDestinoRequest solicitud,
            CancellationToken ct)
        {
            return this.ToActionResult(
                await _destinos.ActualizarAsync(id, solicitud, ct));
        }

        [HttpPost("{id:int}/desactivar")]
        [RequierePermiso("destino.deactivate")]
        public async Task<IActionResult> Desactivar(
            int id,
            CancellationToken ct)
        {
            return this.ToActionResult(
                await _destinos.CambiarEstadoAsync(id, false, ct));
        }

        [HttpPost("{id:int}/activar")]
        [RequierePermiso("destino.deactivate")]
        public async Task<IActionResult> Activar(
            int id,
            CancellationToken ct)
        {
            return this.ToActionResult(
                await _destinos.CambiarEstadoAsync(id, true, ct));
        }
    }
}
