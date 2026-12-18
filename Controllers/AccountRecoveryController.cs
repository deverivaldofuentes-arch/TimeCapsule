using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TimeCapsule.Models.ViewModels.Account;
using TimeCapsule.Services.Identity;
using TimeCapsule.Services.Security;

namespace TimeCapsule.Controllers;

[Route("Account/Recovery")]
[AllowAnonymous]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AccountRecoveryController : Controller
{
    private readonly IAccountRecoveryService _recoveryService;

    public AccountRecoveryController(
        IAccountRecoveryService recoveryService)
    {
        _recoveryService = recoveryService;
    }

    [HttpGet("")]
    [AllowAnonymous]
    public IActionResult Start() =>
        View("Request", new AccountRecoveryRequestViewModel());

    [HttpPost("")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Submit(
        AccountRecoveryRequestViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View("Request", model);
        }

        var result = await _recoveryService.RequestAsync(
            model.Identifier,
            model.PhoneNumber,
            model.RecoveryCode,
            HashIpAddress(),
            cancellationToken);

        return View("RequestConfirmation", new AccountRecoveryConfirmationViewModel
        {
            RequestId = result.RequestId ?? Guid.NewGuid(),
            ContinuationCredential = result.ContinuationCredential ?? string.Empty
        });
    }

    [HttpGet("Reset")]
    [AllowAnonymous]
    public IActionResult Reset() => View(new AccountRecoveryResetViewModel());

    [HttpPost("Reset")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Reset(
        AccountRecoveryResetViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _recoveryService.ResetPasswordAsync(
            model.RequestId,
            model.ContinuationCredential,
            model.NewPassword,
            HashIpAddress(),
            cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ??
                "El enlace no es válido o ha expirado.");
            return View(model);
        }

        return RedirectToAction(nameof(ResetConfirmation));
    }

    [HttpGet("ResetConfirmation")]
    [AllowAnonymous]
    public IActionResult ResetConfirmation()
    {
        return View();
    }

    private string HashIpAddress()
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return SecurityHash.Sha256(ip);
    }
}
