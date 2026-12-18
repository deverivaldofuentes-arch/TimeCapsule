using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.Milestones;
using TimeCapsule.Services.Goals;
using TimeCapsule.Services.Milestones;

namespace TimeCapsule.Controllers;

/// <summary>
/// Controlador MVC para la gestión integral de hitos (Milestones) vinculados a objetivos.
/// </summary>
[Authorize]
public class MilestonesController : Controller
{
    private readonly IMilestoneService _milestoneService;

    public MilestonesController(IMilestoneService milestoneService)
    {
        _milestoneService = milestoneService;
    }

    [HttpGet]
    /// <summary>
    /// Crea una entidad a partir de la entrada recibida o prepara el modelo de creación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="goalId">Entrada utilizada por Create.</param>
    /// <param name="cancellationToken">Entrada utilizada por Create.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Create(int goalId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _milestoneService.GetCreateContextAsync(goalId, userId, cancellationToken);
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
    /// Crea una entidad a partir de la entrada recibida o prepara el modelo de creación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="model">Entrada utilizada por Create.</param>
    /// <param name="cancellationToken">Entrada utilizada por Create.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Create(CreateMilestoneViewModel model, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var contextCheck = await _milestoneService.GetCreateContextAsync(model.GoalId, userId, cancellationToken);
        if (contextCheck.Status == GoalOperationStatus.NotFound)
        {
            return NotFound();
        }

        if (contextCheck.Status == GoalOperationStatus.Forbidden)
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            PopulateCreateContext(model, contextCheck.Data!);
            return View(model);
        }

        var result = await _milestoneService.CreateMilestoneAsync(userId, model, cancellationToken);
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
            ModelState.AddModelError(result.ErrorField ?? string.Empty, result.ErrorMessage ?? "No fue posible crear el hito.");
            PopulateCreateContext(model, contextCheck.Data!);
            return View(model);
        }

        TempData["ToastSuccess"] = "Hito creado correctamente.";
        return RedirectToAction("Details", "Goals", new { id = result.GoalId });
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

        var result = await _milestoneService.GetMilestoneDetailsAsync(id, userId, cancellationToken);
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

        var result = await _milestoneService.GetMilestoneForEditAsync(id, userId, cancellationToken);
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
    public async Task<IActionResult> Edit(int id, EditMilestoneViewModel model, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            var access = await PopulateEditMetadataAsync(id, userId, model, cancellationToken);
            if (access == GoalOperationStatus.NotFound)
            {
                return NotFound();
            }

            if (access == GoalOperationStatus.Forbidden)
            {
                return Forbid();
            }

            return View(model);
        }

        var result = await _milestoneService.UpdateMilestoneAsync(id, userId, model, cancellationToken);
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
            ModelState.AddModelError(result.ErrorField ?? string.Empty, result.ErrorMessage ?? "No fue posible actualizar el hito.");
            await PopulateEditMetadataAsync(id, userId, model, cancellationToken);
            return View(model);
        }

        TempData["ToastSuccess"] = "Hito actualizado correctamente.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Valida y cambia el estado de la entidad según las reglas correspondientes. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por ChangeStatus.</param>
    /// <param name="newStatus">Entrada utilizada por ChangeStatus.</param>
    /// <param name="expectedUpdatedAtTicks">Entrada utilizada por ChangeStatus.</param>
    /// <param name="false">Entrada utilizada por ChangeStatus.</param>
    /// <param name="cancellationToken">Entrada utilizada por ChangeStatus.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    /// <summary>
    /// Valida y cambia el estado de la entidad según las reglas correspondientes. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por ChangeStatus.</param>
    /// <param name="newStatus">Entrada utilizada por ChangeStatus.</param>
    /// <param name="expectedUpdatedAtTicks">Entrada utilizada por ChangeStatus.</param>
    /// <param name="false">Entrada utilizada por ChangeStatus.</param>
    /// <param name="cancellationToken">Entrada utilizada por ChangeStatus.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> ChangeStatus(
        int id,
        MilestoneStatus newStatus,
        long? expectedUpdatedAtTicks,
        bool returnToGoalDetails = false,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _milestoneService.ChangeStatusAsync(
            id,
            userId,
            newStatus,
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
            TempData["ToastError"] = result.ErrorMessage ?? "No fue posible cambiar el estado del hito.";
        }
        else
        {
            TempData["ToastSuccess"] = newStatus == MilestoneStatus.Completed
                ? "Hito completado."
                : "Estado del hito actualizado.";
        }

        if (returnToGoalDetails && result.GoalId.HasValue)
        {
            return RedirectToAction("Details", "Goals", new { id = result.GoalId.Value });
        }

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

        var result = await _milestoneService.GetMilestoneForDeleteAsync(id, userId, cancellationToken);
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
    /// <param name="expectedUpdatedAtTicks">Entrada utilizada por DeleteConfirmed.</param>
    /// <param name="cancellationToken">Entrada utilizada por DeleteConfirmed.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> DeleteConfirmed(
        int id,
        long? expectedUpdatedAtTicks,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _milestoneService.DeleteMilestoneAsync(id, userId, expectedUpdatedAtTicks, cancellationToken);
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
            TempData["ToastError"] = result.ErrorMessage ?? "No fue posible eliminar el hito.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["ToastSuccess"] = "Hito eliminado correctamente.";
        return RedirectToAction("Details", "Goals", new { id = result.GoalId });
    }

    private static void PopulateCreateContext(CreateMilestoneViewModel target, CreateMilestoneViewModel context)
    {
        target.GoalTitle = context.GoalTitle;
        target.GoalStartDate = context.GoalStartDate;
        target.GoalProgressMode = context.GoalProgressMode;
    }

    private async Task<GoalOperationStatus> PopulateEditMetadataAsync(
        int id,
        Guid userId,
        EditMilestoneViewModel model,
        CancellationToken cancellationToken)
    {
        var current = await _milestoneService.GetMilestoneForEditAsync(id, userId, cancellationToken);
        if (current.Succeeded && current.Data is not null)
        {
            model.GoalId = current.Data.GoalId;
            model.GoalTitle = current.Data.GoalTitle;
            model.GoalStartDate = current.Data.GoalStartDate;
            model.GoalProgressMode = current.Data.GoalProgressMode;
            model.Status = current.Data.Status;
        }

        return current.Status;
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out userId);
    }
}
