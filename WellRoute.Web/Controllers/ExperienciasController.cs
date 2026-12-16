using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WellRoute.Web.Mock;
using WellRoute.Web.Models;
using WellRoute.Web.Services;

namespace WellRoute.Web.Controllers;

[Authorize]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class ExperienciasController(
    AdminApiClient api) : AdminControllerBase
{
    [HttpGet]
    public async Task<IActionResult> MiMundo(CancellationToken ct)
    {
        var token = await ObtenerTokenAsync();

        if (string.IsNullOrEmpty(token))
            return Challenge();

        var respuesta = await api.ObtenerMiMundoAsync(token, ct);

        var redireccion = await ResolverSesionAsync(respuesta);

        if (redireccion is not null)
            return redireccion;

        if (!respuesta.Exitosa || respuesta.Datos is null)
        {
            return View(new MiMundoViewModel
            {
                Error = respuesta.Mensaje
                    ?? "No se pudo cargar tu recorrido. Intenta nuevamente."
            });
        }

        return View(new MiMundoViewModel
        {
            Mundo = respuesta.Datos
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuardarPais(
        string codigoPais,
        bool? visitado,
        CancellationToken ct)
    {
        if (!ModelState.IsValid ||
            string.IsNullOrWhiteSpace(codigoPais) ||
            visitado is null)
        {
            TempData["Error"] = "Selecciona un país y una acción válida.";
            return RedirectToAction(nameof(MiMundo));
        }

        var token = await ObtenerTokenAsync();

        if (string.IsNullOrEmpty(token))
            return Challenge();

        var respuesta = await api.GuardarPaisVisitadoAsync(
            token,
            codigoPais.Trim(),
            visitado.Value,
            ct);

        var redireccion = await ResolverSesionAsync(respuesta);

        if (redireccion is not null)
            return redireccion;

        if (!respuesta.Exitosa)
        {
            TempData["Error"] = respuesta.Mensaje
                ?? "No se pudo guardar el cambio.";
        }
        else
        {
            TempData["Mensaje"] = visitado.Value
                ? "País marcado como visitado."
                : "La visita fue retirada.";
        }

        return RedirectToAction(nameof(MiMundo));
    }

    // Estas dos pantallas conservan su demostración actual.
    [HttpGet]
    public IActionResult BucketList(
        string? categoria,
        string? estado) =>
        View(DatosDemo.Bucket(categoria, estado));

    [HttpGet]
    public IActionResult Presupuesto() => RedirectToAction("Index", "Presupuesto");
}