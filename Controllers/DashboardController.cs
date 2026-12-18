using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TimeCapsule.Services.Dashboard;

namespace TimeCapsule.Controllers;

[Authorize]
/// <summary>
/// Controlador MVC que expone las operaciones HTTP del ámbito dashboard y traduce los datos y resultados a vistas, redirecciones o respuestas HTTP.
/// </summary>
public sealed class DashboardController : Controller
{
    private readonly IDashboardService _dashboardService;

    /// <summary>
    /// Ejecuta la operación DashboardController con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="dashboardService">Entrada utilizada por DashboardController.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet]
    /// <summary>
    /// Obtiene y presenta la vista o colección principal. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="cancellationToken">Entrada utilizada por Index.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(raw, out var userId))
        {
            return Challenge();
        }

        return View(await _dashboardService.GetAsync(userId, cancellationToken));
    }
}
