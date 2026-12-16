using System.Net;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using WellRoute.Web.Models;
using WellRoute.Web.Services;

namespace WellRoute.Web.Controllers;

// Ficha pública de un destino.
public sealed class DestinosController(AdminApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Detalle(
        int id,
        CancellationToken ct)
    {
        // Primero se obtiene el destino local.
        var respuesta = await api.ObtenerDestinoPublicoAsync(id, ct);

        if (!respuesta.Exitosa || respuesta.Datos is null)
        {
            TempData["Error"] = respuesta.Estado == HttpStatusCode.NotFound
                ? "Ese destino no existe o ya no está disponible."
                : "No se pudo cargar el destino. Intenta de nuevo.";

            return RedirectToAction("Index", "Home");
        }

        // La información externa es complementaria. Se piden a la vez
        // para que la ficha no espere una consulta tras otra.
        var tareaPais = api.ObtenerPaisDestinoAsync(id, ct);
        var tareaNoticias = api.ObtenerNoticiasDestinoAsync(id, ct);

        await Task.WhenAll(tareaPais, tareaNoticias);

        var respuestaPais = await tareaPais;
        var respuestaNoticias = await tareaNoticias;

        var pais = respuestaPais.Exitosa
            ? respuestaPais.Datos
            : null;

        var puedeFavoritos = false;
        var esFavorito = false;

        // Se conserva el funcionamiento actual de favoritos.
        if (User.Identity?.IsAuthenticated == true)
        {
            var token = await HttpContext.GetTokenAsync("access_token");

            if (!string.IsNullOrEmpty(token))
            {
                var favoritos = await api.ListarIdsFavoritosAsync(
                    token,
                    ct);

                if (favoritos.Exitosa && favoritos.Datos is not null)
                {
                    puedeFavoritos = true;
                    esFavorito = favoritos.Datos.Contains(id);
                }
            }
        }

        return View(new DestinoFichaViewModel
        {
            Destino = respuesta.Datos,
            PuedeFavoritos = puedeFavoritos,
            EsFavorito = esFavorito,
            Clima = clima.Exitosa ? clima.Datos : null,
            Lugares = lugares.Exitosa ? lugares.Datos : null,
            Pais = pais,

            ErrorPais = pais is null
                ? "Información del país no disponible en este momento."
                : null,

            Noticias = respuestaNoticias.Exitosa
                ? respuestaNoticias.Datos
                : null,

            ErrorNoticias = respuestaNoticias.Exitosa
                ? null
                : "Las noticias no están disponibles en este momento."
        });
    }
}
