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
