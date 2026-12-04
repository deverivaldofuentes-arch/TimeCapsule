using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TimeCapsule.Models.ViewModels.TimeCapsules;
using TimeCapsule.Services.TimeCapsules;

namespace TimeCapsule.Controllers;

[Authorize]
public sealed class TimeCapsulesController : Controller
{
    private readonly ITimeCapsuleService _timeCapsuleService;

    public TimeCapsulesController(ITimeCapsuleService timeCapsuleService)
    {
        _timeCapsuleService = timeCapsuleService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        return View(await _timeCapsuleService.GetIndexAsync(userId, cancellationToken));
    }

    [HttpGet]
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
