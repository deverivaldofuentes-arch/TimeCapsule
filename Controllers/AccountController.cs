using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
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
    public IActionResult RotateRecoveryCodes() =>
        View(new RotateRecoveryCodesViewModel());

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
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
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToLocal(returnUrl);
        }

        return View(new LoginViewModel { ReturnUrl = SanitizeReturnUrl(returnUrl) });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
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

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        _logger.LogInformation("Sesión cerrada por el usuario.");
        return RedirectToAction(nameof(Login));
    }


    [HttpGet]
    [AllowAnonymous]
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
