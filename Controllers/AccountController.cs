using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.Account;
using TimeCapsule.Services.Identity;

namespace TimeCapsule.Controllers;

/// <summary>
/// Controlador de autenticación, registro, cierre de sesión y gestión de códigos de recuperación.
/// </summary>
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _db;
    private readonly RecoveryCodeService _recoveryCodeService;
    private readonly ILogger<AccountController> _logger;

    /// <summary>
    /// Ejecuta la operación AccountController con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="userManager">Entrada utilizada por AccountController.</param>
    /// <param name="signInManager">Entrada utilizada por AccountController.</param>
    /// <param name="db">Entrada utilizada por AccountController.</param>
    /// <param name="recoveryCodeService">Entrada utilizada por AccountController.</param>
    /// <param name="logger">Entrada utilizada por AccountController.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    /// <summary>
    /// Ejecuta la operación AccountController con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="userManager">Entrada utilizada por AccountController.</param>
    /// <param name="signInManager">Entrada utilizada por AccountController.</param>
    /// <param name="db">Entrada utilizada por AccountController.</param>
    /// <param name="recoveryCodeService">Entrada utilizada por AccountController.</param>
    /// <param name="logger">Entrada utilizada por AccountController.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext db,
        RecoveryCodeService recoveryCodeService,
        ILogger<AccountController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
        _recoveryCodeService = recoveryCodeService;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    /// <summary>
    /// Valida y registra una cuenta nueva según las reglas de Identity. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="null">Entrada utilizada por Register.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public IActionResult Register(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToLocal(returnUrl);
        }

        return View(new RegisterViewModel { ReturnUrl = SanitizeReturnUrl(returnUrl) });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    /// <summary>
    /// Valida y registra una cuenta nueva según las reglas de Identity. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="model">Entrada utilizada por Register.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToLocal(model.ReturnUrl);
        }

        model.ReturnUrl = SanitizeReturnUrl(model.ReturnUrl);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var normalizedEmail = model.Email.Trim().ToLowerInvariant();
        var existingUser = await _userManager.FindByEmailAsync(normalizedEmail);
        if (existingUser is not null)
        {
            ModelState.AddModelError(nameof(model.Email), "Ya existe una cuenta registrada con este correo electrónico.");
            return View(model);
        }

        var now = DateTimeOffset.UtcNow;
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = model.UserName.Trim(),
            Email = normalizedEmail,
            DisplayName = model.DisplayName.Trim(),
            PhoneNumber = model.PhoneNumber.Trim(),
            TimeZoneId = "UTC",
            CreatedAt = now,
            UpdatedAt = now
        };

        await using var transaction = await _db.Database.BeginTransactionAsync();
        var createResult = await _userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            await transaction.RollbackAsync();
            MapIdentityErrorsToModelState(createResult.Errors, duplicateEmailField: nameof(model.Email));
            return View(model);
        }

        var recoveryCodes = await _recoveryCodeService.GenerateAsync(user);
        _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
        {
            Id = Guid.NewGuid(),
            TargetUserId = user.Id,
            Action = "RecoveryCodesIssued",
            Outcome = "Success",
            OccurredAt = DateTimeOffset.UtcNow,
            Details = "Códigos de recuperación iniciales generados."
        });
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        _logger.LogInformation("Nueva cuenta registrada con Id {UserId}.", user.Id);
        await _signInManager.SignInAsync(user, isPersistent: false);
        return View("RecoveryCodes", new RecoveryCodesViewModel
        {
            Codes = recoveryCodes,
            ReturnUrl = model.ReturnUrl
        });
    }

    [HttpGet]
    [Authorize]
    /// <summary>
    /// Genera y registra nuevos códigos de recuperación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public IActionResult RotateRecoveryCodes() =>
        View(new RotateRecoveryCodesViewModel());

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    /// <summary>
    /// Genera y registra nuevos códigos de recuperación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="model">Entrada utilizada por RotateRecoveryCodes.</param>
    /// <param name="cancellationToken">Entrada utilizada por RotateRecoveryCodes.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> RotateRecoveryCodes(
        RotateRecoveryCodesViewModel model,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var passwordCheck = await _signInManager.CheckPasswordSignInAsync(
            user,
            model.CurrentPassword,
            lockoutOnFailure: true);
        if (!passwordCheck.Succeeded)
        {
            ModelState.AddModelError(
                nameof(model.CurrentPassword),
                "La contraseña actual no es válida.");
            return View(model);
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        IReadOnlyList<string> codes;
        try
        {
            codes = await _recoveryCodeService.GenerateAsync(user, cancellationToken);
            _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
            {
                Id = Guid.NewGuid(),
                ActorUserId = user.Id,
                TargetUserId = user.Id,
                Action = "RecoveryCodesRotated",
                Outcome = "Success",
                OccurredAt = DateTimeOffset.UtcNow
            });
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            TempData["ToastError"] = "Los códigos cambiaron en otra sesión. Vuelve a cargar e inténtalo nuevamente.";
            return RedirectToAction(nameof(RotateRecoveryCodes));
        }

        return View("RecoveryCodes", new RecoveryCodesViewModel
        {
            Codes = codes,
            ReturnUrl = Url.Action("Index", "Profile")
        });
    }

    [HttpGet]
    [AllowAnonymous]
    /// <summary>
    /// Valida las credenciales o el estado de inicio de sesión y devuelve la respuesta de autenticación correspondiente. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="null">Entrada utilizada por Login.</param>
    /// <param name="false">Entrada utilizada por Login.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public IActionResult Login(string? returnUrl = null, bool temporaryPasswordExpired = false)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToLocal(returnUrl);
        }

        ViewData["TemporaryPasswordExpired"] = temporaryPasswordExpired;
        return View(new LoginViewModel
        {
            Email = TempData["RecoveryLoginEmail"] as string ?? string.Empty,
            ReturnUrl = SanitizeReturnUrl(returnUrl)
        });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    /// <summary>
    /// Valida las credenciales o el estado de inicio de sesión y devuelve la respuesta de autenticación correspondiente. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="model">Entrada utilizada por Login.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToLocal(model.ReturnUrl);
        }

        model.ReturnUrl = SanitizeReturnUrl(model.ReturnUrl);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var normalizedEmail = model.Email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Correo electrónico o contraseña incorrectos.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            user,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            if (user.RequiresPasswordChange)
            {
                if (user.TemporaryPasswordExpiresAt <= DateTimeOffset.UtcNow)
                {
                    await _signInManager.SignOutAsync();
                    ModelState.AddModelError(
                        string.Empty,
                        "La contraseña temporal venció. Inicia una nueva solicitud de recuperación.");
                    return View(model);
                }

                return RedirectToAction(nameof(ChangeTemporaryPassword));
            }

            _logger.LogInformation("Usuario {UserId} inició sesión correctamente.", user.Id);
            return RedirectToLocal(model.ReturnUrl);
        }

        if (result.IsLockedOut)
        {
            _logger.LogWarning("Cuenta {UserId} bloqueada temporalmente por intentos fallidos.", user.Id);
            ModelState.AddModelError(
                string.Empty,
                "La cuenta está temporalmente bloqueada por múltiples intentos fallidos. Inténtalo nuevamente en unos minutos.");
            return View(model);
        }

        if (result.IsNotAllowed)
        {
            ModelState.AddModelError(
                string.Empty,
                "No se puede iniciar sesión con esta cuenta. Verifica las credenciales e inténtalo nuevamente.");
            return View(model);
        }

        ModelState.AddModelError(string.Empty, "Correo electrónico o contraseña incorrectos.");
        return View(model);
    }

    [HttpGet]
    [Authorize]
    /// <summary>
    /// Carga o valida el cambio de contraseña temporal y aplica la actualización correspondiente. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> ChangeTemporaryPassword()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        if (!user.RequiresPasswordChange)
        {
            return RedirectToAction(nameof(ChangePassword));
        }

        if (user.TemporaryPasswordExpiresAt <= DateTimeOffset.UtcNow)
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login), new { temporaryPasswordExpired = true });
        }

        return View(new TemporaryPasswordChangeViewModel());
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    /// <summary>
    /// Carga o valida el cambio de contraseña temporal y aplica la actualización correspondiente. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="model">Entrada utilizada por ChangeTemporaryPassword.</param>
    /// <param name="cancellationToken">Entrada utilizada por ChangeTemporaryPassword.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> ChangeTemporaryPassword(
        TemporaryPasswordChangeViewModel model,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        if (!user.RequiresPasswordChange)
        {
            return RedirectToAction(nameof(ChangePassword));
        }

        if (user.TemporaryPasswordExpiresAt <= DateTimeOffset.UtcNow)
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login), new { temporaryPasswordExpired = true });
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
        var resetResult = await _userManager.ResetPasswordAsync(user, resetToken, model.NewPassword);
        if (!resetResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            MapIdentityErrorsToModelState(resetResult.Errors);
            return View(model);
        }

        var stampResult = await _userManager.UpdateSecurityStampAsync(user);
        if (!stampResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            MapIdentityErrorsToModelState(stampResult.Errors);
            return View(model);
        }

        user.RequiresPasswordChange = false;
        user.TemporaryPasswordExpiresAt = null;
        var changedAt = DateTimeOffset.UtcNow;
        user.UpdatedAt = changedAt;
        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            MapIdentityErrorsToModelState(updateResult.Errors);
            return View(model);
        }

        var recoveryRequest = await _db.AccountRecoveryRequests
            .Where(request =>
                request.RequestedUserId == user.Id &&
                request.RequestKind == AccountRecoveryRequestKind.PasswordRecovery &&
                request.Status == AccountRecoveryStatus.Approved)
            .OrderByDescending(request => request.ApprovedAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (recoveryRequest is not null)
        {
            _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
            {
                Id = Guid.NewGuid(),
                RecoveryRequestId = recoveryRequest.Id,
                TargetUserId = user.Id,
                ActorUserId = user.Id,
                Action = "TemporaryPasswordChanged",
                Outcome = "Success",
                OccurredAt = changedAt,
                Details = "La contraseña temporal se cambió por una contraseña definitiva."
            });
            await _db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        await _signInManager.SignOutAsync();
        TempData["ToastSuccess"] = "La contraseña se actualizó correctamente.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [Authorize]
    /// <summary>
    /// Carga o valida el cambio de contraseña y aplica la actualización correspondiente. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> ChangePassword()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        if (user.RequiresPasswordChange)
        {
            return RedirectToAction(nameof(ChangeTemporaryPassword));
        }

        return View(new ChangePasswordViewModel());
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    /// <summary>
    /// Carga o valida el cambio de contraseña y aplica la actualización correspondiente. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="model">Entrada utilizada por ChangePassword.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        if (user.RequiresPasswordChange)
        {
            return RedirectToAction(nameof(ChangeTemporaryPassword));
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _userManager.ChangePasswordAsync(
            user,
            model.CurrentPassword,
            model.NewPassword);
        if (!result.Succeeded)
        {
            MapIdentityErrorsToModelState(result.Errors);
            return View(model);
        }

        await _signInManager.RefreshSignInAsync(user);
        TempData["ToastSuccess"] = "La contraseña se actualizó correctamente.";
        return RedirectToAction(nameof(HomeController.Index), "Home");
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Cierra la sesión del usuario actual. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        _logger.LogInformation("Sesión cerrada por el usuario.");
        return RedirectToAction(nameof(Login));
    }


    [HttpGet]
    [AllowAnonymous]
    /// <summary>
    /// Ejecuta la operación AccessDenied con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    private string? SanitizeReturnUrl(string? returnUrl)
    {
        return !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? returnUrl
            : null;
    }

    private IActionResult RedirectToLocal(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction(nameof(HomeController.Index), "Home");
    }

    private void MapIdentityErrorsToModelState(IEnumerable<IdentityError> errors, string? duplicateEmailField = null)
    {
        var errorList = errors.ToList();
        var hasDuplicateEmail = errorList.Any(e => e.Code == "DuplicateEmail");

        foreach (var error in errorList)
        {
            if (error.Code == "DuplicateUserName" && hasDuplicateEmail)
            {
                continue;
            }

            switch (error.Code)
            {
                case "DuplicateEmail":
                case "DuplicateUserName":
                    ModelState.AddModelError(
                        duplicateEmailField ?? string.Empty,
                        "Ya existe una cuenta registrada con este correo electrónico.");
                    break;
                case "InvalidToken":
                    ModelState.AddModelError(string.Empty, "El enlace de restablecimiento es inválido o ha expirado.");
                    break;
                case "PasswordTooShort":
                    ModelState.AddModelError(string.Empty, "La contraseña debe tener al menos 8 caracteres.");
                    break;
                case "PasswordRequiresDigit":
                    ModelState.AddModelError(string.Empty, "La contraseña debe incluir al menos un número (0-9).");
                    break;
                case "PasswordRequiresLower":
                    ModelState.AddModelError(string.Empty, "La contraseña debe incluir al menos una letra minúscula.");
                    break;
                case "PasswordRequiresUpper":
                    ModelState.AddModelError(string.Empty, "La contraseña debe incluir al menos una letra mayúscula.");
                    break;
                case "PasswordRequiresNonAlphanumeric":
                    ModelState.AddModelError(string.Empty, "La contraseña debe incluir al menos un carácter especial.");
                    break;
                case "PasswordRequiresUniqueChars":
                    ModelState.AddModelError(string.Empty, "La contraseña debe contener al menos 4 caracteres diferentes.");
                    break;
                default:
                    ModelState.AddModelError(string.Empty, "No se pudo completar la operación con los datos ingresados.");
                    break;
            }
        }
    }
}
