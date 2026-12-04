using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.ViewModels.Account;
using TimeCapsule.Services.Email;
using TimeCapsule.Services.Identity;

namespace TimeCapsule.Controllers;

/// <summary>
/// Controlador de autenticación, registro, cierre de sesión, confirmación de correo y recuperación de contraseña.
/// </summary>
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IEmailSender _emailSender;
    private readonly IdentityPolicyOptions _identityPolicy;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IEmailSender emailSender,
        IOptions<IdentityPolicyOptions> identityPolicy,
        IWebHostEnvironment environment,
        ILogger<AccountController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _emailSender = emailSender;
        _identityPolicy = identityPolicy.Value;
        _environment = environment;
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
            UserName = normalizedEmail,
            Email = normalizedEmail,
            DisplayName = model.DisplayName.Trim(),
            TimeZoneId = "UTC",
            CreatedAt = now,
            UpdatedAt = now
        };

        var createResult = await _userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            MapIdentityErrorsToModelState(createResult.Errors, duplicateEmailField: nameof(model.Email));
            return View(model);
        }

        _logger.LogInformation("Nueva cuenta registrada con Id {UserId}.", user.Id);

        if (_identityPolicy.RequireConfirmedAccount)
        {
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var callbackUrl = BuildSafeCallbackUrl(
                nameof(ConfirmEmail),
                new { userId = user.Id, token = encodedToken });

            EmailSendResult? sendResult = null;
            if (!string.IsNullOrWhiteSpace(callbackUrl) && !string.IsNullOrWhiteSpace(user.Email))
            {
                var safeUrl = HtmlEncoder.Default.Encode(callbackUrl);
                var body = $"""
                    <p>Bienvenido a TimeCapsule.</p>
                    <p>Confirma tu correo electrónico haciendo clic en el siguiente enlace:</p>
                    <p><a href="{safeUrl}">Confirmar mi cuenta</a></p>
                    """;
                sendResult = await _emailSender.SendEmailAsync(user.Email, "Confirma tu cuenta de TimeCapsule", body);
            }

            var emailSent = sendResult?.Succeeded == true;
            var pendingModel = new ConfirmEmailViewModel
            {
                Succeeded = false,
                PendingConfirmationNotice = true,
                EmailProviderConfigured = sendResult?.ProviderConfigured == true,
                Title = "Confirma tu correo electrónico",
                StatusMessage = emailSent
                    ? "Hemos enviado un enlace de confirmación a tu correo electrónico. Revisa tu bandeja de entrada para activar tu cuenta."
                    : sendResult?.ProviderConfigured == true
                        ? "Tu cuenta fue creada, pero ocurrió un error al enviar el correo de confirmación. Intenta nuevamente más tarde."
                        : "Tu cuenta fue creada, pero la confirmación por correo requiere configurar un proveedor SMTP operativo en este entorno."
            };

            return View(nameof(ConfirmEmail), pendingModel);
        }

        await _signInManager.SignInAsync(user, isPersistent: false);
        return RedirectToLocal(model.ReturnUrl);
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
            var passwordValid = await _userManager.CheckPasswordAsync(user, model.Password);
            ModelState.AddModelError(
                string.Empty,
                passwordValid
                    ? "Tu cuenta requiere confirmación de correo antes de iniciar sesión."
                    : "Correo electrónico o contraseña incorrectos.");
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
    public IActionResult ForgotPassword()
    {
        return View(new ForgotPasswordViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var normalizedEmail = model.Email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);

        if (user is not null && (!_identityPolicy.RequireConfirmedAccount || await _userManager.IsEmailConfirmedAsync(user)))
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

            var callbackUrl = BuildSafeCallbackUrl(
                nameof(ResetPassword),
                new { email = user.Email, token = encodedToken });

            if (!string.IsNullOrWhiteSpace(callbackUrl) && !string.IsNullOrWhiteSpace(user.Email))
            {
                var safeUrl = HtmlEncoder.Default.Encode(callbackUrl);
                var body = $"""
                    <p>Recibimos una solicitud para restablecer tu contraseña de TimeCapsule.</p>
                    <p>Si fuiste tú, utiliza el siguiente enlace seguro (expira en 2 horas):</p>
                    <p><a href="{safeUrl}">Restablecer contraseña</a></p>
                    <p>Si no solicitaste este cambio, puedes ignorar este correo.</p>
                    """;

                await _emailSender.SendEmailAsync(user.Email, "Recuperación de contraseña - TimeCapsule", body);
            }
        }

        return RedirectToAction(nameof(ForgotPasswordConfirmation));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ForgotPasswordConfirmation()
    {
        ViewBag.EmailProviderConfigured = _emailSender.IsConfigured;
        return View();
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ResetPassword(string? token = null, string? email = null)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            ModelState.AddModelError(string.Empty, "El enlace de restablecimiento no es válido o está incompleto.");
            ViewBag.HasMissingToken = true;
            return View(new ResetPasswordViewModel { Email = email ?? string.Empty });
        }

        return View(new ResetPasswordViewModel
        {
            Token = token,
            Email = email ?? string.Empty
        });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string decodedToken;
        try
        {
            decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(model.Token));
        }
        catch (FormatException)
        {
            ModelState.AddModelError(string.Empty, "El enlace de restablecimiento es inválido o ha expirado.");
            return View(model);
        }

        var normalizedEmail = model.Email.Trim().ToLowerInvariant();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "El enlace de restablecimiento es inválido o ha expirado.");
            return View(model);
        }

        var result = await _userManager.ResetPasswordAsync(user, decodedToken, model.NewPassword);
        if (result.Succeeded)
        {
            _logger.LogInformation("Contraseña restablecida para el usuario {UserId}.", user.Id);
            return RedirectToAction(nameof(ResetPasswordConfirmation));
        }

        MapIdentityErrorsToModelState(result.Errors);
        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ResetPasswordConfirmation()
    {
        return View();
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> ConfirmEmail(string? userId = null, string? token = null)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token) || !Guid.TryParse(userId, out var parsedUserId))
        {
            return View(CreateInvalidConfirmEmailModel());
        }

        string decodedToken;
        try
        {
            decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
        }
        catch (FormatException)
        {
            return View(CreateInvalidConfirmEmailModel());
        }

        var user = await _userManager.FindByIdAsync(parsedUserId.ToString());
        if (user is null)
        {
            return View(CreateInvalidConfirmEmailModel());
        }

        var result = await _userManager.ConfirmEmailAsync(user, decodedToken);
        return View(new ConfirmEmailViewModel
        {
            Succeeded = result.Succeeded,
            Title = result.Succeeded ? "Correo confirmado" : "No fue posible confirmar la cuenta",
            StatusMessage = result.Succeeded
                ? "Tu correo electrónico fue verificado correctamente. Ya puedes iniciar sesión en TimeCapsule."
                : "El enlace de confirmación es inválido o ha expirado."
        });
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    private static ConfirmEmailViewModel CreateInvalidConfirmEmailModel() => new()
    {
        Succeeded = false,
        Title = "No fue posible confirmar la cuenta",
        StatusMessage = "El enlace de confirmación es inválido o ha expirado."
    };

    private string? BuildSafeCallbackUrl(string actionName, object routeValues)
    {
        var relativePath = Url.Action(actionName, "Account", routeValues);
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(_identityPolicy.PublicBaseUrl) &&
            Uri.TryCreate(_identityPolicy.PublicBaseUrl, UriKind.Absolute, out var configuredBase) &&
            (configuredBase.Scheme == Uri.UriSchemeHttps || _environment.IsDevelopment()))
        {
            return new Uri(configuredBase, relativePath).ToString();
        }

        if (_environment.IsDevelopment())
        {
            return Url.Action(actionName, "Account", routeValues, Request.Scheme);
        }

        _logger.LogError(
            "IdentityPolicy:PublicBaseUrl no está configurado en un entorno no-Development; se omite la generación del enlace {ActionName} para prevenir Host Header Injection.",
            actionName);
        return null;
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
