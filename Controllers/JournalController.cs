using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TimeCapsule.Models.ViewModels.Journal;
using TimeCapsule.Services.Journal;

namespace TimeCapsule.Controllers;

[Authorize]
public sealed class JournalController : Controller
{
    private readonly IJournalService _journalService;

    public JournalController(IJournalService journalService)
    {
        _journalService = journalService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? search,
        string? tag,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        return View(await _journalService.GetIndexAsync(
            userId,
            search,
            tag,
            page,
            cancellationToken));
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        return View(await _journalService.GetCreateModelAsync(userId, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        JournalEntryFormViewModel model,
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

        var result = await _journalService.CreateAsync(userId, model, cancellationToken);
        if (result.Status == JournalOperationStatus.Forbidden)
        {
            return Forbid();
        }

        if (!result.Succeeded || !result.EntryId.HasValue)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "No fue posible guardar el recuerdo.");
            await PopulateCreateOptionsAsync(model, userId, cancellationToken);
            return View(model);
        }

        TempData["ToastSuccess"] = "Recuerdo guardado correctamente.";
        return RedirectToAction(nameof(Details), new { id = result.EntryId.Value });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _journalService.GetDetailsAsync(id, userId, cancellationToken);
        return result.Status switch
        {
            JournalOperationStatus.NotFound => NotFound(),
            JournalOperationStatus.Forbidden => Forbid(),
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

        var result = await _journalService.GetEditModelAsync(id, userId, cancellationToken);
        return result.Status switch
        {
            JournalOperationStatus.NotFound => NotFound(),
            JournalOperationStatus.Forbidden => Forbid(),
            _ => View(result.Data!)
        };
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        JournalEntryFormViewModel model,
        CancellationToken cancellationToken)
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
            var current = await _journalService.GetEditModelAsync(id, userId, cancellationToken);
            if (current.Status == JournalOperationStatus.NotFound)
            {
                return NotFound();
            }

            if (current.Status == JournalOperationStatus.Forbidden)
            {
                return Forbid();
            }

            model.AvailableJourneys = current.Data!.AvailableJourneys;
            model.AvailableGoals = current.Data.AvailableGoals;
            return View(model);
        }

        var result = await _journalService.UpdateAsync(id, userId, model, cancellationToken);
        if (result.Status == JournalOperationStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == JournalOperationStatus.Forbidden)
        {
            return Forbid();
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "No fue posible actualizar el recuerdo.");
            var current = await _journalService.GetEditModelAsync(id, userId, cancellationToken);
            if (current.Succeeded)
            {
                model.AvailableJourneys = current.Data!.AvailableJourneys;
                model.AvailableGoals = current.Data.AvailableGoals;
            }

            return View(model);
        }

        TempData["ToastSuccess"] = "Recuerdo actualizado correctamente.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _journalService.GetDetailsAsync(id, userId, cancellationToken);
        if (result.Status == JournalOperationStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == JournalOperationStatus.Forbidden || !result.Data!.CanDelete)
        {
            return Forbid();
        }

        return View(result.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(
        int id,
        long expectedUpdatedAtTicks,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _journalService.DeleteAsync(
            id,
            userId,
            expectedUpdatedAtTicks,
            cancellationToken);
        if (result.Status == JournalOperationStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == JournalOperationStatus.Forbidden)
        {
            return Forbid();
        }

        if (result.Status == JournalOperationStatus.Conflict)
        {
            return Conflict(result.ErrorMessage);
        }

        TempData["ToastSuccess"] = "Recuerdo eliminado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateCreateOptionsAsync(
        JournalEntryFormViewModel model,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var defaults = await _journalService.GetCreateModelAsync(userId, cancellationToken);
        model.AvailableJourneys = defaults.AvailableJourneys;
        model.AvailableGoals = defaults.AvailableGoals;
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out userId);
    }
}
