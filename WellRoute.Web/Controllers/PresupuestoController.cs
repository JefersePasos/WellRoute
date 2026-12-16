using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WellRoute.Models.Dtos;
using WellRoute.Web.Models;
using WellRoute.Web.Services;

namespace WellRoute.Web.Controllers;

// Mi presupuesto: viajes y gastos del usuario. La API valida el permiso y que cada viaje sea suyo.
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PresupuestoController(AdminApiClient api) : AdminControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Index(int? id, CancellationToken ct)
    {
        var token = await ObtenerTokenAsync();
        if (string.IsNullOrEmpty(token))
            return Challenge();

        var lista = await api.ListarViajesAsync(token, ct);

        var redireccion = await ResolverSesionAsync(lista);
        if (redireccion is not null)
            return redireccion;

        if (!lista.Exitosa || lista.Datos is null)
        {
            ViewBag.Error = lista.Mensaje ?? "No se pudieron cargar tus viajes.";
            return View(new PresupuestoPaginaViewModel());
        }

        var viajes = lista.Datos;
        if (viajes.Count == 0)
            return View(new PresupuestoPaginaViewModel { Viajes = viajes });

        // Si no se pide uno (o no es del usuario), se abre el más reciente.
        var elegido = viajes.FirstOrDefault(v => v.ViajeID == id) ?? viajes[0];

        var detalle = await api.ObtenerPresupuestoAsync(token, elegido.ViajeID, ct);

        redireccion = await ResolverSesionAsync(detalle);
        if (redireccion is not null)
            return redireccion;

        if (!detalle.Exitosa || detalle.Datos is null)
            ViewBag.Error = detalle.Mensaje ?? "No se pudo cargar el presupuesto del viaje.";

        return View(new PresupuestoPaginaViewModel { Viajes = viajes, Actual = detalle.Datos });
    }

    // ---------- Viajes ----------

    [HttpGet]
    public async Task<IActionResult> CrearViaje(CancellationToken ct) =>
        View("ViajeFormulario", await ConDestinosAsync(new ViajeFormViewModel(), ct));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearViaje(ViajeFormViewModel modelo, CancellationToken ct)
    {
        var token = await ObtenerTokenAsync();
        if (string.IsNullOrEmpty(token))
            return Challenge();

        if (ModelState.IsValid)
        {
            var respuesta = await api.CrearViajeAsync(token, ComoSolicitud(modelo), ct);

            var redireccion = await ResolverSesionAsync(respuesta);
            if (redireccion is not null)
                return redireccion;

            if (respuesta.Exitosa)
            {
                TempData["Mensaje"] = "Viaje creado.";
                return RedirectToAction(nameof(Index), new { id = respuesta.Datos?.ViajeID });
            }

            ModelState.AddModelError(string.Empty, respuesta.Mensaje ?? "No se pudo crear el viaje.");
        }

        return View("ViajeFormulario", await ConDestinosAsync(modelo, ct));
    }

    [HttpGet]
    public async Task<IActionResult> EditarViaje(int id, CancellationToken ct)
    {
        var token = await ObtenerTokenAsync();
        if (string.IsNullOrEmpty(token))
            return Challenge();

        var respuesta = await api.ObtenerPresupuestoAsync(token, id, ct);

        var redireccion = await ResolverSesionAsync(respuesta);
        if (redireccion is not null)
            return redireccion;

        if (!respuesta.Exitosa || respuesta.Datos is null)
        {
            TempData["Error"] = respuesta.Mensaje ?? "No se pudo cargar el viaje.";
            return RedirectToAction(nameof(Index));
        }

        var v = respuesta.Datos;

        return View("ViajeFormulario", await ConDestinosAsync(new ViajeFormViewModel
        {
            ViajeID = v.ViajeID,
            Nombre = v.Nombre,
            DestinoID = v.DestinoID,
            FechaInicio = v.FechaInicio,
            FechaFin = v.FechaFin,
            Personas = v.Personas,
            Moneda = v.Moneda,
            PresupuestoMaximo = v.PresupuestoMaximo
        }, ct));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarViaje(int id, ViajeFormViewModel modelo, CancellationToken ct)
    {
        var token = await ObtenerTokenAsync();
        if (string.IsNullOrEmpty(token))
            return Challenge();

        modelo.ViajeID = id;

        if (ModelState.IsValid)
        {
            var respuesta = await api.ActualizarViajeAsync(token, id, ComoSolicitud(modelo), ct);

            var redireccion = await ResolverSesionAsync(respuesta);
            if (redireccion is not null)
                return redireccion;

            if (respuesta.Exitosa)
            {
                TempData["Mensaje"] = "Viaje actualizado.";
                return RedirectToAction(nameof(Index), new { id });
            }

            ModelState.AddModelError(string.Empty, respuesta.Mensaje ?? "No se pudo actualizar el viaje.");
        }

        return View("ViajeFormulario", await ConDestinosAsync(modelo, ct));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarViaje(int id, CancellationToken ct)
    {
        var token = await ObtenerTokenAsync();
        if (string.IsNullOrEmpty(token))
            return Challenge();

        var respuesta = await api.EliminarViajeAsync(token, id, ct);

        var redireccion = await ResolverSesionAsync(respuesta);
        if (redireccion is not null)
            return redireccion;

        if (respuesta.Exitosa)
            TempData["Mensaje"] = "Viaje eliminado.";
        else
            TempData["Error"] = respuesta.Mensaje ?? "No se pudo eliminar el viaje.";

        return RedirectToAction(nameof(Index));
    }

    // ---------- Gastos ----------

    [HttpGet]
    public async Task<IActionResult> CrearGasto(int viajeId, CancellationToken ct)
    {
        var token = await ObtenerTokenAsync();
        if (string.IsNullOrEmpty(token))
            return Challenge();

        // Se consulta el viaje para comprobar que existe y proponer su moneda.
        var respuesta = await api.ObtenerPresupuestoAsync(token, viajeId, ct);

        var redireccion = await ResolverSesionAsync(respuesta);
        if (redireccion is not null)
            return redireccion;

        if (!respuesta.Exitosa || respuesta.Datos is null)
        {
            TempData["Error"] = respuesta.Mensaje ?? "No se pudo cargar el viaje.";
            return RedirectToAction(nameof(Index));
        }

        return View("GastoFormulario", new GastoFormViewModel
        {
            ViajeID = viajeId,
            Moneda = respuesta.Datos.Moneda,
            Estado = EstadosGasto.Estimado
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearGasto(GastoFormViewModel modelo, CancellationToken ct)
    {
        var token = await ObtenerTokenAsync();
        if (string.IsNullOrEmpty(token))
            return Challenge();

        if (ModelState.IsValid)
        {
            var respuesta = await api.AgregarGastoAsync(token, modelo.ViajeID, ComoSolicitud(modelo), ct);

            var redireccion = await ResolverSesionAsync(respuesta);
            if (redireccion is not null)
                return redireccion;

            if (respuesta.Exitosa)
            {
                TempData["Mensaje"] = "Gasto agregado.";
                return RedirectToAction(nameof(Index), new { id = modelo.ViajeID });
            }

            ModelState.AddModelError(string.Empty, respuesta.Mensaje ?? "No se pudo agregar el gasto.");
        }

        return View("GastoFormulario", modelo);
    }

    [HttpGet]
    public async Task<IActionResult> EditarGasto(int viajeId, int gastoId, CancellationToken ct)
    {
        var token = await ObtenerTokenAsync();
        if (string.IsNullOrEmpty(token))
            return Challenge();

        var respuesta = await api.ObtenerPresupuestoAsync(token, viajeId, ct);

        var redireccion = await ResolverSesionAsync(respuesta);
        if (redireccion is not null)
            return redireccion;

        var gasto = respuesta.Datos?.Gastos.FirstOrDefault(g => g.GastoID == gastoId);
        if (!respuesta.Exitosa || gasto is null)
        {
            TempData["Error"] = respuesta.Mensaje ?? "No se encontró el gasto.";
            return RedirectToAction(nameof(Index), new { id = viajeId });
        }

        return View("GastoFormulario", new GastoFormViewModel
        {
            GastoID = gasto.GastoID,
            ViajeID = viajeId,
            Concepto = gasto.Concepto,
            Detalle = gasto.Detalle,
            Categoria = gasto.Categoria,
            Estado = gasto.Estado,
            Monto = gasto.Monto,
            Moneda = gasto.Moneda,
            Deposito = gasto.Deposito
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarGasto(GastoFormViewModel modelo, CancellationToken ct)
    {
        var token = await ObtenerTokenAsync();
        if (string.IsNullOrEmpty(token))
            return Challenge();

        if (modelo.GastoID is not int gastoId)
            return RedirectToAction(nameof(Index), new { id = modelo.ViajeID });

        if (ModelState.IsValid)
        {
            var respuesta = await api.ActualizarGastoAsync(token, modelo.ViajeID, gastoId, ComoSolicitud(modelo), ct);

            var redireccion = await ResolverSesionAsync(respuesta);
            if (redireccion is not null)
                return redireccion;

            if (respuesta.Exitosa)
            {
                TempData["Mensaje"] = "Gasto actualizado.";
                return RedirectToAction(nameof(Index), new { id = modelo.ViajeID });
            }

            ModelState.AddModelError(string.Empty, respuesta.Mensaje ?? "No se pudo actualizar el gasto.");
        }

        return View("GastoFormulario", modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarGasto(int viajeId, int gastoId, CancellationToken ct)
    {
        var token = await ObtenerTokenAsync();
        if (string.IsNullOrEmpty(token))
            return Challenge();

        var respuesta = await api.EliminarGastoAsync(token, viajeId, gastoId, ct);

        var redireccion = await ResolverSesionAsync(respuesta);
        if (redireccion is not null)
            return redireccion;

        if (respuesta.Exitosa)
            TempData["Mensaje"] = "Gasto eliminado.";
        else
            TempData["Error"] = respuesta.Mensaje ?? "No se pudo eliminar el gasto.";

        return RedirectToAction(nameof(Index), new { id = viajeId });
    }

    // El selector de destino usa el catálogo público. Si falla, el viaje se puede crear sin destino.
    private async Task<ViajeFormViewModel> ConDestinosAsync(ViajeFormViewModel modelo, CancellationToken ct)
    {
        var respuesta = await api.ListarDestinosPublicosAsync(null, null, ct);
        modelo.DestinosDisponibles = respuesta.Exitosa && respuesta.Datos is not null
            ? respuesta.Datos
            : new List<DestinoListaDto>();

        return modelo;
    }

    private static GuardarViajeRequest ComoSolicitud(ViajeFormViewModel modelo) => new()
    {
        Nombre = modelo.Nombre,
        DestinoID = modelo.DestinoID,
        FechaInicio = modelo.FechaInicio,
        FechaFin = modelo.FechaFin,
        Personas = modelo.Personas,
        Moneda = modelo.Moneda,
        PresupuestoMaximo = modelo.PresupuestoMaximo
    };

    private static GuardarGastoRequest ComoSolicitud(GastoFormViewModel modelo) => new()
    {
        Concepto = modelo.Concepto,
        Detalle = modelo.Detalle,
        Categoria = modelo.Categoria,
        Monto = modelo.Monto,
        Moneda = modelo.Moneda,
        Estado = modelo.Estado,
        Deposito = modelo.Deposito
    };
}
