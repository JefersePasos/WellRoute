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

        // La información externa es complementaria: se pide en paralelo para no hacer esperar
        // de más a quien abre la ficha, y si una falla las demás secciones siguen funcionando.
        var climaTarea = api.ObtenerClimaDestinoAsync(id, ct);
        var lugaresTarea = api.ObtenerLugaresDestinoAsync(id, ct);
        var paisTarea = api.ObtenerPaisDestinoAsync(id, ct);
        var noticiasTarea = api.ObtenerNoticiasDestinoAsync(id, ct);
        var cuandoIrTarea = api.ObtenerCuandoIrDestinoAsync(id, ct);
        var feriadosTarea = api.ObtenerFeriadosDestinoAsync(id, ct);
        var sismosTarea = api.ObtenerSismosDestinoAsync(id, ct);
        var emblematicosTarea = api.ObtenerEmblematicosDestinoAsync(id, ct);
        var fotosTarea = api.ObtenerFotosDestinoAsync(id, ct);
        var videosTarea = api.ObtenerVideosDestinoAsync(id, ct);

        await Task.WhenAll(
            climaTarea, lugaresTarea, paisTarea, noticiasTarea,
            cuandoIrTarea, feriadosTarea, sismosTarea,
            emblematicosTarea, fotosTarea, videosTarea);

        var clima = await climaTarea;
        var lugares = await lugaresTarea;
        var respuestaPais = await paisTarea;
        var respuestaNoticias = await noticiasTarea;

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
            CuandoIr = cuandoIrTarea.Result.Exitosa ? cuandoIrTarea.Result.Datos : null,
            Feriados = feriadosTarea.Result.Exitosa ? feriadosTarea.Result.Datos : null,
            Sismos = sismosTarea.Result.Exitosa ? sismosTarea.Result.Datos : null,
            Emblematicos = emblematicosTarea.Result.Exitosa ? emblematicosTarea.Result.Datos : null,
            Fotos = fotosTarea.Result.Exitosa ? fotosTarea.Result.Datos : null,
            Videos = videosTarea.Result.Exitosa ? videosTarea.Result.Datos : null,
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
