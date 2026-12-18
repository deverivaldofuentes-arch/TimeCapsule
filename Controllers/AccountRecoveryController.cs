using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.ViewModels.Account;
using TimeCapsule.Services.Identity;
using TimeCapsule.Services.Security;

namespace TimeCapsule.Controllers;

[Route("Account/Recovery")]
[AllowAnonymous]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
/// <summary>
/// Controlador MVC que expone las operaciones HTTP del ámbito account recovery y traduce los datos y resultados a vistas, redirecciones o respuestas HTTP.
/// </summary>
public sealed class AccountRecoveryController : Controller
{
    private const string PasswordResetAuthorizationCookie = "TimeCapsule.RecoveryPasswordReset";
    private const string PasswordResetAuthorizationCookiePath = "/Account/Recovery/ResetPassword";

    private readonly IAccountRecoveryService _recoveryService;
    private readonly IAccountRecoveryPhoneProofService _phoneProofService;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IdentityOptions _identityOptions;

    /// <summary>
    /// Ejecuta la operación AccountRecoveryController con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="recoveryService">Entrada utilizada por AccountRecoveryController.</param>
    /// <param name="phoneProofService">Entrada utilizada por AccountRecoveryController.</param>
    /// <param name="signInManager">Entrada utilizada por AccountRecoveryController.</param>
    /// <param name="identityOptions">Entrada utilizada por AccountRecoveryController.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public AccountRecoveryController(
        IAccountRecoveryService recoveryService,
        IAccountRecoveryPhoneProofService phoneProofService,
        SignInManager<ApplicationUser> signInManager,
        IOptions<IdentityOptions> identityOptions)
    {
        _recoveryService = recoveryService;
        _phoneProofService = phoneProofService;
        _signInManager = signInManager;
        _identityOptions = identityOptions.Value;
    }

    [HttpGet("")]
    [AllowAnonymous]
    /// <summary>
    /// Ejecuta la operación Start con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public IActionResult Start() =>
        View("Request", new AccountRecoveryRequestViewModel());

    [HttpPost("")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    /// <summary>
    /// Ejecuta la operación Submit con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="model">Entrada utilizada por Submit.</param>
    /// <param name="cancellationToken">Entrada utilizada por Submit.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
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

    [HttpGet("NoCodes")]
    [AllowAnonymous]
    /// <summary>
    /// Ejecuta la operación NoCodes con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public IActionResult NoCodes() =>
        View(new AccountRecoveryCodeRenewalRequestViewModel());

    [HttpPost("NoCodes")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    /// <summary>
    /// Ejecuta la operación NoCodes con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="model">Entrada utilizada por NoCodes.</param>
    /// <param name="cancellationToken">Entrada utilizada por NoCodes.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> NoCodes(
        AccountRecoveryCodeRenewalRequestViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View("NoCodes", model);
        }

        var result = await _recoveryService.RequestCodeRenewalAsync(
            model.Identifier,
            model.PhoneNumber,
            HashIpAddress(),
            cancellationToken);

        return View("RequestConfirmation", new AccountRecoveryConfirmationViewModel
        {
            RequestId = result.RequestId ?? Guid.NewGuid(),
            ContinuationCredential = result.ContinuationCredential ?? string.Empty
        });
    }

    [HttpPost("VerifyPhoneProof")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    /// <summary>
    /// Ejecuta la operación VerifyPhoneProof con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="model">Entrada utilizada por VerifyPhoneProof.</param>
    /// <param name="cancellationToken">Entrada utilizada por VerifyPhoneProof.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> VerifyPhoneProof(
        AccountRecoveryPhoneProofViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View("PhoneProof", model);
        }

        var result = await _phoneProofService.VerifyAsync(
            model.RequestId,
            model.ContinuationCredential,
            model.VerificationCode,
            HashIpAddress(),
            cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ??
                "El código no es válido, venció o la solicitud no está disponible.");
            return View("PhoneProof", model);
        }

        if (result.PasswordResetAuthorization is not null)
        {
            if (!result.PasswordResetAuthorizationExpiresAt.HasValue)
            {
                throw new InvalidOperationException(
                    "A password-reset authorization was returned without an expiration.");
            }

            Response.Cookies.Append(
                PasswordResetAuthorizationCookie,
                result.PasswordResetAuthorization,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = Request.IsHttps,
                    SameSite = SameSiteMode.Strict,
                    Path = PasswordResetAuthorizationCookiePath,
                    Expires = result.PasswordResetAuthorizationExpiresAt,
                    IsEssential = true
                });
            return RedirectToAction(nameof(ResetPassword));
        }

        return View("PhoneProofConfirmation");
    }

    [HttpGet("ResetPassword")]
    [AllowAnonymous]
    /// <summary>
    /// Valida el contexto de recuperación y actualiza la contraseña. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="cancellationToken">Entrada utilizada por ResetPassword.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> ResetPassword(CancellationToken cancellationToken)
    {
        var authorization = GetPasswordResetAuthorization();
        if (authorization is null ||
            await _recoveryService.GetPasswordResetContextAsync(
                authorization,
                cancellationToken) is null)
        {
            return RestartPasswordReset();
        }

        return View(new RecoveryPasswordResetViewModel());
    }

    [HttpPost("ResetPassword")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    /// <summary>
    /// Valida el contexto de recuperación y actualiza la contraseña. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="model">Entrada utilizada por ResetPassword.</param>
    /// <param name="cancellationToken">Entrada utilizada por ResetPassword.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> ResetPassword(
        RecoveryPasswordResetViewModel model,
        CancellationToken cancellationToken)
    {
        var authorization = GetPasswordResetAuthorization();
        if (authorization is null ||
            await _recoveryService.GetPasswordResetContextAsync(
                authorization,
                cancellationToken) is null)
        {
            return RestartPasswordReset();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _recoveryService.ResetPasswordAsync(
            authorization,
            model.NewPassword,
            HashIpAddress(),
            cancellationToken);
        if (!result.Succeeded)
        {
            if (result.IdentityErrors is not null)
            {
                AddPasswordErrorsToModelState(result.IdentityErrors);
                return View(model);
            }

            return RestartPasswordReset(
                result.ErrorMessage ?? "La autorización expiró. Inicia una nueva solicitud.");
        }

        await _signInManager.SignOutAsync();
        ClearPasswordResetAuthorizationCookie();
        TempData["ToastSuccess"] =
            "Tu contraseña se actualizó correctamente. Inicia sesión con tu correo electrónico y tu nueva contraseña.";
        TempData["RecoveryLoginEmail"] = result.Email ?? string.Empty;
        return RedirectToAction("Login", "Account");
    }

    private string? GetPasswordResetAuthorization() =>
        Request.Cookies.TryGetValue(PasswordResetAuthorizationCookie, out var authorization)
            ? authorization
            : null;

    private void ClearPasswordResetAuthorizationCookie() =>
        Response.Cookies.Delete(
            PasswordResetAuthorizationCookie,
            new CookieOptions
            {
                Path = PasswordResetAuthorizationCookiePath,
                Secure = Request.IsHttps,
                SameSite = SameSiteMode.Strict,
                HttpOnly = true
            });

    private IActionResult RestartPasswordReset(string? message = null)
    {
        ClearPasswordResetAuthorizationCookie();
        TempData["ToastError"] = message ??
            "La autorización no es válida o expiró. Inicia nuevamente la solicitud de recuperación.";
        return RedirectToAction(nameof(Start));
    }

    private void AddPasswordErrorsToModelState(IEnumerable<IdentityError> errors)
    {
        var passwordOptions = _identityOptions.Password;
        foreach (var error in errors)
        {
            var message = error.Code switch
            {
                "PasswordTooShort" =>
                    $"La contraseña debe tener al menos {passwordOptions.RequiredLength} caracteres.",
                "PasswordRequiresDigit" =>
                    "La contraseña debe incluir al menos un número.",
                "PasswordRequiresLower" =>
                    "La contraseña debe incluir al menos una letra minúscula.",
                "PasswordRequiresUpper" =>
                    "La contraseña debe incluir al menos una letra mayúscula.",
                "PasswordRequiresNonAlphanumeric" =>
                    "La contraseña debe incluir al menos un carácter especial.",
                "PasswordRequiresUniqueChars" =>
                    $"La contraseña debe incluir al menos {passwordOptions.RequiredUniqueChars} caracteres diferentes.",
                _ => "La contraseña no cumple los requisitos actuales de Identity."
            };
            ModelState.AddModelError(nameof(RecoveryPasswordResetViewModel.NewPassword), message);
        }
    }

    private string HashIpAddress()
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return SecurityHash.Sha256(ip);
    }
}
