using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.ViewModels.Profile;

namespace TimeCapsule.Controllers;

[Authorize]
public sealed class ProfileController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public ProfileController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var user = await GetCurrentUserAsync(cancellationToken);
        if (user is null)
        {
            return Challenge();
        }

        return View(ToViewModel(user));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(
        ProfileViewModel model,
        CancellationToken cancellationToken)
    {
        var user = await GetCurrentUserAsync(cancellationToken);
        if (user is null)
        {
            return Challenge();
        }

        model.Email = user.Email ?? string.Empty;
        model.AvailableTimeZones = GetTimeZoneOptions(model.TimeZoneId);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var validTimeZone = TimeZoneInfo.GetSystemTimeZones()
            .Any(timeZone => string.Equals(timeZone.Id, model.TimeZoneId, StringComparison.Ordinal));
        if (!validTimeZone)
        {
            ModelState.AddModelError(nameof(model.TimeZoneId), "Selecciona una zona horaria válida.");
            return View(model);
        }

        user.DisplayName = model.DisplayName.Trim();
        user.FirstName = NormalizeOptional(model.FirstName);
        user.LastName = NormalizeOptional(model.LastName);
        user.TimeZoneId = model.TimeZoneId;
        user.UpdatedAt = DateTimeOffset.UtcNow;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            model.AvailableTimeZones = GetTimeZoneOptions(model.TimeZoneId);
            return View(model);
        }

        TempData["ToastSuccess"] = "Perfil actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<ApplicationUser?> GetCurrentUserAsync(CancellationToken cancellationToken)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(raw, out var userId))
        {
            return null;
        }

        return await _userManager.FindByIdAsync(userId.ToString());
    }

    private static ProfileViewModel ToViewModel(ApplicationUser user) =>
        new()
        {
            Email = user.Email ?? string.Empty,
            DisplayName = user.DisplayName,
            FirstName = user.FirstName,
            LastName = user.LastName,
            TimeZoneId = user.TimeZoneId,
            AvailableTimeZones = GetTimeZoneOptions(user.TimeZoneId)
        };

    private static IReadOnlyList<SelectListItem> GetTimeZoneOptions(string selectedTimeZoneId)
    {
        var zones = TimeZoneInfo.GetSystemTimeZones()
            .Select(timeZone => new SelectListItem(
                $"{timeZone.DisplayName} ({timeZone.Id})",
                timeZone.Id,
                string.Equals(timeZone.Id, selectedTimeZoneId, StringComparison.Ordinal)))
            .ToList();

        if (zones.All(option => option.Value != selectedTimeZoneId))
        {
            zones.Insert(0, new SelectListItem(
                $"Zona actual no reconocida ({selectedTimeZoneId})",
                selectedTimeZoneId,
                true));
        }

        return zones;
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
