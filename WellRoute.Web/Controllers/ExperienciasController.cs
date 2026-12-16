using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WellRoute.Models.Dtos;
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

    // ---------- Bucket list ----------

    [HttpGet]
    public async Task<IActionResult> BucketList(string? categoria, string? estado, CancellationToken ct)
    {
        var token = await ObtenerTokenAsync();
        if (string.IsNullOrEmpty(token))
            return Challenge();

        var respuesta = await api.ListarBucketAsync(token, categoria, estado, ct);

        var redireccion = await ResolverSesionAsync(respuesta);
        if (redireccion is not null)
            return redireccion;

        if (!respuesta.Exitosa || respuesta.Datos is null)
        {
            return View(new BucketPaginaViewModel
            {
                Error = respuesta.Mensaje ?? "No se pudo cargar tu bucket list. Intenta nuevamente."
            });
        }

        return View(new BucketPaginaViewModel { Datos = respuesta.Datos });
    }

    [HttpGet]
    public async Task<IActionResult> CrearExperiencia(CancellationToken ct)
    {
        var token = await ObtenerTokenAsync();
        if (string.IsNullOrEmpty(token))
            return Challenge();

        return View("BucketFormulario", await ConOpcionesAsync(new ExperienciaFormViewModel(), token, ct));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearExperiencia(ExperienciaFormViewModel modelo, CancellationToken ct)
    {
        var token = await ObtenerTokenAsync();
        if (string.IsNullOrEmpty(token))
            return Challenge();

        if (ModelState.IsValid)
        {
            var respuesta = await api.CrearExperienciaAsync(token, ComoSolicitud(modelo), ct);

            var redireccion = await ResolverSesionAsync(respuesta);
            if (redireccion is not null)
                return redireccion;

            if (respuesta.Exitosa)
            {
                TempData["Mensaje"] = "Experiencia agregada a tu bucket list.";
                return RedirectToAction(nameof(BucketList));
            }

            ModelState.AddModelError(string.Empty, respuesta.Mensaje ?? "No se pudo guardar la experiencia.");
        }

        return View("BucketFormulario", await ConOpcionesAsync(modelo, token, ct));
    }

    [HttpGet]
    public async Task<IActionResult> EditarExperiencia(int id, CancellationToken ct)
    {
        var token = await ObtenerTokenAsync();
        if (string.IsNullOrEmpty(token))
            return Challenge();

        var respuesta = await api.ObtenerExperienciaAsync(token, id, ct);

        var redireccion = await ResolverSesionAsync(respuesta);
        if (redireccion is not null)
            return redireccion;

        if (!respuesta.Exitosa || respuesta.Datos is null)
        {
            TempData["Error"] = respuesta.Mensaje ?? "No se pudo cargar la experiencia.";
            return RedirectToAction(nameof(BucketList));
        }

        var e = respuesta.Datos;

        return View("BucketFormulario", await ConOpcionesAsync(new ExperienciaFormViewModel
        {
            ExperienciaID = e.ExperienciaID,
            Titulo = e.Titulo,
            CodigoPais = e.CodigoPais,
            DestinoID = e.DestinoID,
            Categoria = e.Categoria,
            CostoEstimado = e.Costo
        }, token, ct));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarExperiencia(int id, ExperienciaFormViewModel modelo, CancellationToken ct)
    {
        var token = await ObtenerTokenAsync();
        if (string.IsNullOrEmpty(token))
            return Challenge();

        modelo.ExperienciaID = id;

        if (ModelState.IsValid)
        {
            var respuesta = await api.ActualizarExperienciaAsync(token, id, ComoSolicitud(modelo), ct);

            var redireccion = await ResolverSesionAsync(respuesta);
            if (redireccion is not null)
                return redireccion;

            if (respuesta.Exitosa)
            {
                TempData["Mensaje"] = "Experiencia actualizada.";
                return RedirectToAction(nameof(BucketList));
            }

            ModelState.AddModelError(string.Empty, respuesta.Mensaje ?? "No se pudo actualizar la experiencia.");
        }

        return View("BucketFormulario", await ConOpcionesAsync(modelo, token, ct));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarExperiencia(
        int id, string? categoria, string? estado, CancellationToken ct)
    {
        var token = await ObtenerTokenAsync();
        if (string.IsNullOrEmpty(token))
            return Challenge();

        var respuesta = await api.EliminarExperienciaAsync(token, id, ct);

        var redireccion = await ResolverSesionAsync(respuesta);
        if (redireccion is not null)
            return redireccion;

        if (respuesta.Exitosa)
            TempData["Mensaje"] = "Experiencia eliminada.";
        else
            TempData["Error"] = respuesta.Mensaje ?? "No se pudo eliminar la experiencia.";

        return RedirectToAction(nameof(BucketList), new { categoria, estado });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarcarExperiencia(
        int id, bool? cumplida, string? categoria, string? estado, CancellationToken ct)
    {
        if (cumplida is null)
        {
            TempData["Error"] = "Indica si la experiencia está cumplida.";
            return RedirectToAction(nameof(BucketList), new { categoria, estado });
        }

        var token = await ObtenerTokenAsync();
        if (string.IsNullOrEmpty(token))
            return Challenge();

        var respuesta = await api.MarcarExperienciaAsync(token, id, cumplida.Value, ct);

        var redireccion = await ResolverSesionAsync(respuesta);
        if (redireccion is not null)
            return redireccion;

        if (!respuesta.Exitosa)
            TempData["Error"] = respuesta.Mensaje ?? "No se pudo guardar el cambio.";
        else
            TempData["Mensaje"] = cumplida.Value
                ? "¡Experiencia cumplida! También marcamos el país como visitado en Mi mundo."
                : "La experiencia volvió a tu lista de pendientes.";

        return RedirectToAction(nameof(BucketList), new { categoria, estado });
    }

    [HttpGet]
    public async Task<IActionResult> AlPresupuesto(int id, CancellationToken ct)
    {
        var token = await ObtenerTokenAsync();
        if (string.IsNullOrEmpty(token))
            return Challenge();

        var modelo = new AlPresupuestoViewModel { ExperienciaID = id };
        var redireccion = await CargarAlPresupuestoAsync(modelo, token, ct);

        return redireccion ?? View("BucketAlPresupuesto", modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AlPresupuesto(AlPresupuestoViewModel modelo, CancellationToken ct)
    {
        var token = await ObtenerTokenAsync();
        if (string.IsNullOrEmpty(token))
            return Challenge();

        if (ModelState.IsValid)
        {
            var respuesta = await api.AgregarExperienciaAlPresupuestoAsync(
                token, modelo.ExperienciaID, modelo.ViajeID, ct);

            var redireccion = await ResolverSesionAsync(respuesta);
            if (redireccion is not null)
                return redireccion;

            if (respuesta.Exitosa)
            {
                TempData["Mensaje"] = "Agregamos la experiencia a tu presupuesto como gasto estimado.";
                return RedirectToAction("Index", "Presupuesto", new { id = modelo.ViajeID });
            }

            ModelState.AddModelError(string.Empty, respuesta.Mensaje ?? "No se pudo agregar al presupuesto.");
        }

        var recarga = await CargarAlPresupuestoAsync(modelo, token, ct);

        return recarga ?? View("BucketAlPresupuesto", modelo);
    }

    // Las dos listas del formulario: países del catálogo y destinos públicos.
    // Si los destinos fallan, la experiencia se puede guardar sin destino.
    private async Task<ExperienciaFormViewModel> ConOpcionesAsync(
        ExperienciaFormViewModel modelo, string token, CancellationToken ct)
    {
        var paises = await api.ListarPaisesBucketAsync(token, ct);
        if (paises.Exitosa && paises.Datos is not null)
            modelo.Paises = paises.Datos;
        else
            ModelState.AddModelError(string.Empty, "No se pudo cargar la lista de países.");

        var destinos = await api.ListarDestinosPublicosAsync(null, null, ct);
        modelo.DestinosDisponibles = destinos.Exitosa && destinos.Datos is not null
            ? destinos.Datos
            : new List<DestinoListaDto>();

        return modelo;
    }

    // Carga la experiencia y los viajes del usuario. Devuelve una redirección si hay que salir de la pantalla.
    private async Task<IActionResult?> CargarAlPresupuestoAsync(
        AlPresupuestoViewModel modelo, string token, CancellationToken ct)
    {
        var experiencia = await api.ObtenerExperienciaAsync(token, modelo.ExperienciaID, ct);

        var redireccion = await ResolverSesionAsync(experiencia);
        if (redireccion is not null)
            return redireccion;

        if (!experiencia.Exitosa || experiencia.Datos is null)
        {
            TempData["Error"] = experiencia.Mensaje ?? "No se pudo cargar la experiencia.";
            return RedirectToAction(nameof(BucketList));
        }

        var viajes = await api.ListarViajesAsync(token, ct);

        redireccion = await ResolverSesionAsync(viajes);
        if (redireccion is not null)
            return redireccion;

        modelo.Experiencia = experiencia.Datos;
        modelo.Viajes = viajes.Exitosa && viajes.Datos is not null ? viajes.Datos : new List<ViajeListaDto>();

        return null;
    }

    private static GuardarExperienciaRequest ComoSolicitud(ExperienciaFormViewModel modelo) => new()
    {
        Titulo = modelo.Titulo,
        CodigoPais = modelo.CodigoPais,
        DestinoID = modelo.DestinoID,
        Categoria = modelo.Categoria,
        CostoEstimado = modelo.CostoEstimado
    };

    [HttpGet]
    public IActionResult Presupuesto() => RedirectToAction("Index", "Presupuesto");
}
