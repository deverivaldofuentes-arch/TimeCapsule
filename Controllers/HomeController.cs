using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TimeCapsule.Models;

namespace TimeCapsule.Controllers;

[Authorize]
/// <summary>
/// Controlador MVC que expone las operaciones HTTP del ámbito home y traduce los datos y resultados a vistas, redirecciones o respuestas HTTP.
/// </summary>
public class HomeController : Controller
{
    /// <summary>
    /// Obtiene y presenta la vista o colección principal. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public IActionResult Index()
    {
        return RedirectToAction("Index", "Dashboard");
    }

    [AllowAnonymous]
    /// <summary>
    /// Ejecuta la operación Privacy con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public IActionResult Privacy()
    {
        return View();
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    /// <summary>
    /// Ejecuta la operación Error con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
