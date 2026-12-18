using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.RateLimiting;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.ViewModels.Profile;
using TimeCapsule.Data;
using Microsoft.EntityFrameworkCore;
using TimeCapsule.Services.Media;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Controllers;

[Authorize]
/// <summary>
/// Controlador MVC que expone las operaciones HTTP del ámbito profile y traduce los datos y resultados a vistas, redirecciones o respuestas HTTP.
/// </summary>
public sealed class ProfileController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _db;
    private readonly IImageService _imageService;

    /// <summary>
    /// Ejecuta la operación ProfileController con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="userManager">Entrada utilizada por ProfileController.</param>
    /// <param name="db">Entrada utilizada por ProfileController.</param>
    /// <param name="imageService">Entrada utilizada por ProfileController.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public ProfileController(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext db,
        IImageService imageService)
    {
        _userManager = userManager;
        _db = db;
        _imageService = imageService;
    }

    [HttpGet]
    /// <summary>
    /// Obtiene y presenta la vista o colección principal. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="cancellationToken">Entrada utilizada por Index.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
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
    /// <summary>
    /// Obtiene y presenta la vista o colección principal. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="model">Entrada utilizada por Index.</param>
    /// <param name="cancellationToken">Entrada utilizada por Index.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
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
        model.PhoneNumber = user.PhoneNumber;
        model.PhoneNumberConfirmed = user.PhoneNumberConfirmed;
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

        var publicSlug = NormalizePublicSlug(model.PublicSlug);
        if (model.PublicProfileEnabled && publicSlug is null)
        {
            ModelState.AddModelError(
                nameof(model.PublicSlug),
                "Ingresa un identificador público válido.");
            return View(model);
        }

        if (publicSlug is not null)
        {
            var slugExists = await _db.Users
                .AsNoTracking()
                .AnyAsync(u =>
                    u.Id != user.Id &&
                    u.PublicSlug == publicSlug,
                    cancellationToken);
            if (slugExists)
            {
                ModelState.AddModelError(
                    nameof(model.PublicSlug),
                    "Ese identificador público ya está en uso.");
                return View(model);
            }
        }

        user.DisplayName = model.DisplayName.Trim();
        user.FirstName = NormalizeOptional(model.FirstName);
        user.LastName = NormalizeOptional(model.LastName);
        user.TimeZoneId = model.TimeZoneId;
        user.PublicProfileEnabled = model.PublicProfileEnabled;
        user.PublicBio = NormalizeOptional(model.PublicBio);
        user.PublicSlug = NormalizePublicSlug(model.PublicSlug);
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    /// <summary>
    /// Ejecuta la operación UpdatePhone con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="model">Entrada utilizada por UpdatePhone.</param>
    /// <param name="cancellationToken">Entrada utilizada por UpdatePhone.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> UpdatePhone(
        PhoneNumberUpdateViewModel model,
        CancellationToken cancellationToken)
    {
        var user = await GetCurrentUserAsync(cancellationToken);
        if (user is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            TempData["ToastError"] = ModelState.Values
                .SelectMany(value => value.Errors)
                .Select(error => error.ErrorMessage)
                .FirstOrDefault(message => !string.IsNullOrWhiteSpace(message))
                ?? "Revisa los datos del teléfono.";
            return RedirectToAction(nameof(Index));
        }

        var passwordCheck = await _userManager.CheckPasswordAsync(user, model.CurrentPassword);
        if (!passwordCheck)
        {
            TempData["ToastError"] = "La contraseña actual no es válida.";
            return RedirectToAction(nameof(Index));
        }

        var phoneNumber = model.PhoneNumber.Trim();
        if (string.Equals(user.PhoneNumber, phoneNumber, StringComparison.Ordinal))
        {
            TempData["ToastSuccess"] = "El teléfono no cambió.";
            return RedirectToAction(nameof(Index));
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var pendingRequests = await _db.AccountRecoveryRequests
            .Where(request =>
                request.RequestedUserId == user.Id &&
                (request.Status == AccountRecoveryStatus.Pending ||
                 request.Status == AccountRecoveryStatus.Approved ||
                 request.Status == AccountRecoveryStatus.ManualReview))
            .ToListAsync(cancellationToken);

        foreach (var request in pendingRequests)
        {
            request.Status = AccountRecoveryStatus.Cancelled;
            request.TokenHash = null;
            request.TokenExpiresAt = null;
            request.UpdatedAt = now;
            request.Version = Guid.NewGuid();
            _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
            {
                Id = Guid.NewGuid(),
                RecoveryRequestId = request.Id,
                TargetUserId = user.Id,
                ActorUserId = user.Id,
                Action = "CancelledByPhoneChange",
                Outcome = "Cancelled",
                OccurredAt = now,
                Details = "Solicitud invalidada porque cambió el teléfono registrado."
            });
        }

        var reservedCodes = await _db.AccountRecoveryCodes
            .Where(code => code.UserId == user.Id && code.ReservedByRequestId != null && code.ConsumedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var code in reservedCodes)
        {
            code.ReservedByRequestId = null;
            code.Version = Guid.NewGuid();
        }

        user.PhoneNumber = phoneNumber;
        user.PhoneNumberConfirmed = false;
        user.UpdatedAt = now;
        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            TempData["ToastError"] = updateResult.Errors.FirstOrDefault()?.Description
                ?? "No fue posible actualizar el teléfono.";
            return RedirectToAction(nameof(Index));
        }

        _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
        {
            Id = Guid.NewGuid(),
            ActorUserId = user.Id,
            TargetUserId = user.Id,
            Action = "PhoneUpdated",
            Outcome = "Success",
            OccurredAt = now,
            Details = "El teléfono se actualizó y permanece sin confirmar."
        });
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        TempData["ToastSuccess"] = "Teléfono actualizado. No se marcó como confirmado.";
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

    [HttpGet]
    [AllowAnonymous]
    [Route("/u/{slug}")]
    /// <summary>
    /// Obtiene el perfil público visible para la identidad solicitada. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="slug">Entrada utilizada por PublicProfile.</param>
    /// <param name="cancellationToken">Entrada utilizada por PublicProfile.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> PublicProfile(
        string slug,
        CancellationToken cancellationToken)
    {
        var normalized = NormalizePublicSlug(slug);
        if (normalized is null)
        {
            return NotFound();
        }

        var user = await _db.Users
            .AsNoTracking()
            .Where(u =>
                u.PublicProfileEnabled &&
                u.PublicSlug == normalized)
            .Select(u => new PublicProfileViewModel
            {
                PublicSlug = u.PublicSlug!,
                DisplayName = u.DisplayName,
                PublicBio = u.PublicBio,
                ProfilePhotoImageId = u.ProfilePhotoImageId,
                ProfileCoverImageId = u.ProfileCoverImageId,
                JoinedAt = u.CreatedAt
            })
            .SingleOrDefaultAsync(cancellationToken);

        return user is null ? NotFound() : View("PublicProfile", user);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Valida y almacena la fotografía de perfil recibida. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="file">Entrada utilizada por UploadPhoto.</param>
    /// <param name="cancellationToken">Entrada utilizada por UploadPhoto.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> UploadPhoto(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var user = await GetCurrentUserAsync(cancellationToken);
        if (user is null)
        {
            return Challenge();
        }

        if (file is null)
        {
            TempData["ToastError"] = "Selecciona una imagen JPG, JPEG o PNG.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _imageService.UploadAsync(
            user.Id,
            file,
            ImageAssetKind.ProfilePhoto,
            cancellationToken);
        if (!result.Succeeded)
        {
            TempData["ToastError"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        var previousId = user.ProfilePhotoImageId;
        user.ProfilePhotoImageId = result.Asset!.Id;
        user.UpdatedAt = DateTimeOffset.UtcNow;
        await _userManager.UpdateAsync(user);
        if (previousId.HasValue)
        {
            await _imageService.DeleteOwnedAsync(user.Id, previousId.Value, cancellationToken);
        }
        TempData["ToastSuccess"] = "Fotografía de perfil actualizada.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Valida y almacena la imagen de portada recibida. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="file">Entrada utilizada por UploadCover.</param>
    /// <param name="cancellationToken">Entrada utilizada por UploadCover.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> UploadCover(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var user = await GetCurrentUserAsync(cancellationToken);
        if (user is null)
        {
            return Challenge();
        }

        if (file is null)
        {
            TempData["ToastError"] = "Selecciona una imagen JPG, JPEG o PNG.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _imageService.UploadAsync(
            user.Id,
            file,
            ImageAssetKind.ProfileCover,
            cancellationToken);
        if (!result.Succeeded)
        {
            TempData["ToastError"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        var previousId = user.ProfileCoverImageId;
        user.ProfileCoverImageId = result.Asset!.Id;
        user.UpdatedAt = DateTimeOffset.UtcNow;
        await _userManager.UpdateAsync(user);
        if (previousId.HasValue)
        {
            await _imageService.DeleteOwnedAsync(user.Id, previousId.Value, cancellationToken);
        }

        TempData["ToastSuccess"] = "Portada de perfil actualizada.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Elimina la fotografía de perfil propiedad del usuario autenticado. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="cancellationToken">Entrada utilizada por RemovePhoto.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> RemovePhoto(CancellationToken cancellationToken)
    {
        var user = await GetCurrentUserAsync(cancellationToken);
        if (user is null)
        {
            return Challenge();
        }

        if (user.ProfilePhotoImageId.HasValue)
        {
            await _imageService.DeleteOwnedAsync(
                user.Id,
                user.ProfilePhotoImageId.Value,
                cancellationToken);
            user.ProfilePhotoImageId = null;
            await _userManager.UpdateAsync(user);
        }

        TempData["ToastSuccess"] = "Fotografía de perfil eliminada.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Elimina la imagen de portada o la asociación actual. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="cancellationToken">Entrada utilizada por RemoveCover.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> RemoveCover(CancellationToken cancellationToken)
    {
        var user = await GetCurrentUserAsync(cancellationToken);
        if (user is null)
        {
            return Challenge();
        }

        if (user.ProfileCoverImageId.HasValue)
        {
            await _imageService.DeleteOwnedAsync(
                user.Id,
                user.ProfileCoverImageId.Value,
                cancellationToken);
            user.ProfileCoverImageId = null;
            await _userManager.UpdateAsync(user);
        }

        TempData["ToastSuccess"] = "Portada de perfil eliminada.";
        return RedirectToAction(nameof(Index));
    }

    private static ProfileViewModel ToViewModel(ApplicationUser user) =>
        new()
        {
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            PhoneNumberConfirmed = user.PhoneNumberConfirmed,
            DisplayName = user.DisplayName,
            FirstName = user.FirstName,
            LastName = user.LastName,
            TimeZoneId = user.TimeZoneId,
            PublicProfileEnabled = user.PublicProfileEnabled,
            PublicSlug = user.PublicSlug,
            PublicBio = user.PublicBio,
            ProfilePhotoImageId = user.ProfilePhotoImageId,
            ProfileCoverImageId = user.ProfileCoverImageId,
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

    private static string? NormalizePublicSlug(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = new string(value.Trim()
            .ToLowerInvariant()
            .Select(ch => char.IsLetterOrDigit(ch) ? ch : '-')
            .Where(ch => ch == '-' || char.IsLetterOrDigit(ch))
            .ToArray())
            .Trim('-');

        while (normalized.Contains("--"))
        {
            normalized = normalized.Replace("--", "-");
        }

        return normalized.Length is > 0 and <= 60
            ? normalized
            : null;
    }
}
