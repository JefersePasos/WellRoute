using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WellRoute.Web.Mock;

namespace WellRoute.Web.Controllers;

// Pantallas de demostración. Requieren sesión porque son personales,
// pero sus datos son de ejemplo hasta que backend los exponga.
[Authorize]
public sealed class ExperienciasController : Controller
{
    [HttpGet]
    public IActionResult MiMundo() => View(DatosDemo.Mundo);

    [HttpGet]
    public IActionResult BucketList(string? categoria, string? estado) =>
        View(DatosDemo.Bucket(categoria, estado));

    [HttpGet]
    public IActionResult Presupuesto() => RedirectToAction("Index", "Presupuesto");
}