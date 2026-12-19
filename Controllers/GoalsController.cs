using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.Goals;
using TimeCapsule.Services.Goals;

namespace TimeCapsule.Controllers;

/// <summary>
/// Controlador MVC para la gestión de objetivos personales y compartidos.
/// </summary>
[Authorize]
public class GoalsController : Controller
{
    private readonly IGoalService _goalService;
    private readonly IGoalInvitationService _goalInvitationService;

    /// <summary>
    /// Ejecuta la operación GoalsController con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="goalService">Entrada utilizada por GoalsController.</param>
    /// <param name="goalInvitationService">Entrada utilizada por GoalsController.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public GoalsController(
        IGoalService goalService,
        IGoalInvitationService goalInvitationService)
    {
        _goalService = goalService;
        _goalInvitationService = goalInvitationService;
    }

    [HttpGet]
    /// <summary>
    /// Obtiene y presenta la vista o colección principal. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="filter">Entrada utilizada por Index.</param>
    /// <param name="cancellationToken">Entrada utilizada por Index.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Index(
        [FromQuery] GoalListFilterViewModel filter,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var viewModel = await _goalService.GetGoalsAsync(userId, filter, cancellationToken);
        var invitations = await _goalInvitationService.GetMyInvitationsAsync(
            userId,
            cancellationToken);
        viewModel.PendingInvitations = invitations
            .Where(i => i.Status == GoalInvitationStatus.Pending)
            .ToList();
        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Invitations(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var invitations = await _goalInvitationService.GetMyInvitationsAsync(
            userId,
            cancellationToken);

        return View(invitations);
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

        var model = new CreateGoalViewModel
        {
            StartDate = DateOnly.FromDateTime(DateTime.UtcNow),
            AvailableJourneys = await _goalService.GetWritableSharedJourneysAsync(userId, cancellationToken)
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Crea una entidad a partir de la entrada recibida o prepara el modelo de creación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="model">Entrada utilizada por Create.</param>
    /// <param name="cancellationToken">Entrada utilizada por Create.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Create(CreateGoalViewModel model, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        if (model.TargetDate.HasValue && model.TargetDate.Value < model.StartDate)
        {
            ModelState.AddModelError(
                nameof(model.TargetDate),
                "La fecha objetivo no puede ser anterior a la fecha de inicio.");
        }

        if (!ModelState.IsValid)
        {
            model.AvailableJourneys = await _goalService.GetWritableSharedJourneysAsync(userId, cancellationToken);
            return View(model);
        }

        var result = await _goalService.CreateGoalAsync(userId, model, cancellationToken);
        if (result.Status == GoalOperationStatus.Forbidden)
        {
            return Forbid();
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(result.ErrorField ?? string.Empty, result.ErrorMessage ?? "No fue posible crear el objetivo.");
            model.AvailableJourneys = await _goalService.GetWritableSharedJourneysAsync(userId, cancellationToken);
            return View(model);
        }

        TempData["ToastSuccess"] = "Objetivo creado correctamente.";
        return RedirectToAction(nameof(Details), new { id = result.GoalId });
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

        var result = await _goalService.GetGoalDetailsAsync(id, userId, cancellationToken);
        return result.Status switch
        {
            GoalOperationStatus.NotFound => NotFound(),
            GoalOperationStatus.Forbidden => Forbid(),
            _ => View(result.Data!)
        };
    }

    [HttpGet]
    /// <summary>
    /// Carga o aplica los datos de edición de la entidad solicitada. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por Edit.</param>
    /// <param name="cancellationToken">Entrada utilizada por Edit.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _goalService.GetGoalForEditAsync(id, userId, cancellationToken);
        return result.Status switch
        {
            GoalOperationStatus.NotFound => NotFound(),
            GoalOperationStatus.Forbidden => Forbid(),
            _ => View(result.Data!)
        };
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Carga o aplica los datos de edición de la entidad solicitada. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por Edit.</param>
    /// <param name="model">Entrada utilizada por Edit.</param>
    /// <param name="cancellationToken">Entrada utilizada por Edit.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Edit(int id, EditGoalViewModel model, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        if (id != model.Id)
        {
            return BadRequest();
        }

        if (model.TargetDate.HasValue && model.TargetDate.Value < model.StartDate)
        {
            ModelState.AddModelError(
                nameof(model.TargetDate),
                "La fecha objetivo no puede ser anterior a la fecha de inicio.");
        }

        if (!ModelState.IsValid)
        {
            var accessCheck = await PopulateReadOnlyScopeMetadataAsync(id, userId, model, cancellationToken);
            if (accessCheck == GoalOperationStatus.NotFound)
            {
                return NotFound();
            }

            if (accessCheck == GoalOperationStatus.Forbidden)
            {
                return Forbid();
            }

            return View(model);
        }

        var result = await _goalService.UpdateGoalAsync(id, userId, model, cancellationToken);
        if (result.Status == GoalOperationStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == GoalOperationStatus.Forbidden)
        {
            return Forbid();
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(result.ErrorField ?? string.Empty, result.ErrorMessage ?? "No fue posible actualizar el objetivo.");
            await PopulateReadOnlyScopeMetadataAsync(id, userId, model, cancellationToken);
            return View(model);
        }

        TempData["ToastSuccess"] = "Objetivo actualizado correctamente.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Valida los datos de progreso y actualiza la meta correspondiente. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="model">Entrada utilizada por UpdateProgress.</param>
    /// <param name="cancellationToken">Entrada utilizada por UpdateProgress.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> UpdateProgress(GoalProgressViewModel model, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            TempData["ToastError"] = "El porcentaje de progreso debe estar entre 0 y 100.";
            return RedirectToAction(nameof(Details), new { id = model.GoalId });
        }

        var result = await _goalService.UpdateProgressAsync(
            model.GoalId,
            userId,
            model.Progress,
            model.ExpectedUpdatedAtTicks,
            cancellationToken);

        if (result.Status == GoalOperationStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == GoalOperationStatus.Forbidden)
        {
            return Forbid();
        }

        if (!result.Succeeded)
        {
            TempData["ToastError"] = result.ErrorMessage ?? "No se pudo actualizar el progreso.";
            return RedirectToAction(nameof(Details), new { id = model.GoalId });
        }

        TempData["ToastSuccess"] = "Progreso actualizado correctamente.";
        return RedirectToAction(nameof(Details), new { id = model.GoalId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Valida y cambia el estado de la entidad según las reglas correspondientes. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por ChangeStatus.</param>
    /// <param name="newStatus">Entrada utilizada por ChangeStatus.</param>
    /// <param name="expectedUpdatedAtTicks">Entrada utilizada por ChangeStatus.</param>
    /// <param name="cancellationToken">Entrada utilizada por ChangeStatus.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> ChangeStatus(
        int id,
        GoalStatus newStatus,
        long? expectedUpdatedAtTicks,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _goalService.ChangeStatusAsync(id, userId, newStatus, expectedUpdatedAtTicks, cancellationToken);
        if (result.Status == GoalOperationStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == GoalOperationStatus.Forbidden)
        {
            return Forbid();
        }

        if (!result.Succeeded)
        {
            TempData["ToastError"] = result.ErrorMessage ?? "No se pudo cambiar el estado del objetivo.";
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["ToastSuccess"] = "Estado del objetivo actualizado.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Valida y cambia el modo de cálculo del progreso. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por ChangeProgressMode.</param>
    /// <param name="progressMode">Entrada utilizada por ChangeProgressMode.</param>
    /// <param name="expectedUpdatedAtTicks">Entrada utilizada por ChangeProgressMode.</param>
    /// <param name="cancellationToken">Entrada utilizada por ChangeProgressMode.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> ChangeProgressMode(
        int id,
        GoalProgressMode progressMode,
        long? expectedUpdatedAtTicks,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _goalService.ChangeProgressModeAsync(
            id,
            userId,
            progressMode,
            expectedUpdatedAtTicks,
            cancellationToken);

        if (result.Status == GoalOperationStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == GoalOperationStatus.Forbidden)
        {
            return Forbid();
        }

        if (!result.Succeeded)
        {
            TempData["ToastError"] = result.ErrorMessage ?? "No se pudo cambiar el modo de progreso.";
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["ToastSuccess"] = progressMode == GoalProgressMode.Automatic
            ? "Modo cambiado a Automático y progreso recalculado desde los hitos."
            : "Modo cambiado a Manual conservando el porcentaje actual.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    /// <summary>
    /// Elimina una entidad tras comprobar el contexto y las reglas aplicables. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por Delete.</param>
    /// <param name="cancellationToken">Entrada utilizada por Delete.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _goalService.GetGoalForDeleteAsync(id, userId, cancellationToken);
        return result.Status switch
        {
            GoalOperationStatus.NotFound => NotFound(),
            GoalOperationStatus.Forbidden => Forbid(),
            _ => View(result.Data!)
        };
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Ejecuta la operación DeleteConfirmed con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por DeleteConfirmed.</param>
    /// <param name="cancellationToken">Entrada utilizada por DeleteConfirmed.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _goalService.DeleteGoalAsync(id, userId, cancellationToken);
        if (result.Status == GoalOperationStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == GoalOperationStatus.Forbidden)
        {
            return Forbid();
        }

        if (!result.Succeeded)
        {
            TempData["ToastError"] = result.ErrorMessage ?? "No fue posible eliminar el objetivo.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["ToastSuccess"] = "Objetivo eliminado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<GoalOperationStatus> PopulateReadOnlyScopeMetadataAsync(
        int id,
        Guid userId,
        EditGoalViewModel model,
        CancellationToken cancellationToken)
    {
        var current = await _goalService.GetGoalForEditAsync(id, userId, cancellationToken);
        if (current.Succeeded && current.Data is not null)
        {
            model.IsShared = current.Data.IsShared;
            model.SharedJourneyName = current.Data.SharedJourneyName;
        }

        return current.Status;
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out userId);
    }
}
