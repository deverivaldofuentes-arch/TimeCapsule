using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TimeCapsule.Models.ViewModels.TimeCapsules;
using TimeCapsule.Services.TimeCapsules;

namespace TimeCapsule.Controllers;

[Authorize]
/// <summary>
/// Controlador MVC que expone las operaciones HTTP del ámbito time capsules y traduce los datos y resultados a vistas, redirecciones o respuestas HTTP.
/// </summary>
public sealed class TimeCapsulesController : Controller
{
    private readonly ITimeCapsuleService _timeCapsuleService;

    /// <summary>
    /// Ejecuta la operación TimeCapsulesController con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="timeCapsuleService">Entrada utilizada por TimeCapsulesController.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public TimeCapsulesController(ITimeCapsuleService timeCapsuleService)
    {
        _timeCapsuleService = timeCapsuleService;
    }

    [HttpGet]
    /// <summary>
    /// Obtiene y presenta la vista o colección principal. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="cancellationToken">Entrada utilizada por Index.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        return View(await _timeCapsuleService.GetIndexAsync(userId, cancellationToken));
    }

    [HttpGet]
    /// <summary>
    /// Crea una entidad a partir de la entrada recibida o prepara el modelo de creación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="cancellationToken">Entrada utilizada por Create.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        return View(await _timeCapsuleService.GetCreateModelAsync(userId, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Crea una entidad a partir de la entrada recibida o prepara el modelo de creación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="model">Entrada utilizada por Create.</param>
    /// <param name="cancellationToken">Entrada utilizada por Create.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Create(
        TimeCapsuleFormViewModel model,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            await PopulateCreateOptionsAsync(model, userId, cancellationToken);
            return View(model);
        }

        var result = await _timeCapsuleService.CreateAsync(userId, model, cancellationToken);
        if (!result.Succeeded || !result.CapsuleId.HasValue)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "No fue posible sellar la cápsula.");
            await PopulateCreateOptionsAsync(model, userId, cancellationToken);
            return View(model);
        }

        TempData["ToastSuccess"] = "La cápsula quedó sellada hasta la fecha elegida.";
        return RedirectToAction(nameof(Details), new { id = result.CapsuleId.Value });
    }

    [HttpGet]
    /// <summary>
    /// Obtiene y presenta los datos detallados de la entidad solicitada. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por Details.</param>
    /// <param name="cancellationToken">Entrada utilizada por Details.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _timeCapsuleService.GetDetailsAsync(id, userId, cancellationToken);
        return result.Status == TimeCapsuleOperationStatus.NotFound
            ? NotFound()
            : View(result.Data!);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Ejecuta la operación Open con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por Open.</param>
    /// <param name="cancellationToken">Entrada utilizada por Open.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Open(int id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _timeCapsuleService.OpenAsync(id, userId, cancellationToken);
        if (result.Status == TimeCapsuleOperationStatus.NotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            TempData["ToastError"] = result.ErrorMessage ?? "La cápsula todavía no está disponible.";
        }
        else
        {
            TempData["ToastSuccess"] = "Cápsula abierta.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task PopulateCreateOptionsAsync(
        TimeCapsuleFormViewModel model,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var defaults = await _timeCapsuleService.GetCreateModelAsync(userId, cancellationToken);
        model.AvailableGoals = defaults.AvailableGoals;
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out userId);
    }
}
