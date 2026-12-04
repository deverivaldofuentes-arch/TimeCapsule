using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.SharedJourneys;
using TimeCapsule.Services.Identity;
using TimeCapsule.Services.SharedJourneys;

namespace TimeCapsule.Controllers;

[Authorize]
public sealed class SharedJourneysController : Controller
{
    private readonly ISharedJourneyService _journeyService;
    private readonly IdentityPolicyOptions _identityPolicy;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<SharedJourneysController> _logger;

    public SharedJourneysController(
        ISharedJourneyService journeyService,
        IOptions<IdentityPolicyOptions> identityPolicy,
        IWebHostEnvironment environment,
        ILogger<SharedJourneysController> logger)
    {
        _journeyService = journeyService;
        _identityPolicy = identityPolicy.Value;
        _environment = environment;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        return View(await _journeyService.GetIndexAsync(userId, cancellationToken));
    }

    [HttpGet]
    public IActionResult Create() => View(new CreateSharedJourneyViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CreateSharedJourneyViewModel model,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _journeyService.CreateAsync(userId, model, cancellationToken);
        if (!result.Succeeded || !result.SharedJourneyId.HasValue)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "No fue posible crear el recorrido.");
            return View(model);
        }

        TempData["ToastSuccess"] = "Recorrido compartido creado correctamente.";
        return RedirectToAction(nameof(Details), new { id = result.SharedJourneyId.Value });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _journeyService.GetDetailsAsync(id, userId, cancellationToken);
        return result.Status switch
        {
            SharedJourneyOperationStatus.NotFound => NotFound(),
            SharedJourneyOperationStatus.Forbidden => Forbid(),
            _ => View(result.Data!)
        };
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Invite(
        int id,
        [Bind(Prefix = "Invite")] InviteSharedJourneyMemberViewModel model,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        if (ModelState.IsValid)
        {
            var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
            var relativeUrl = Url.Action(nameof(Accept), "SharedJourneys", new { token });
            var acceptUrl = BuildSafePublicUrl(relativeUrl);
            if (string.IsNullOrWhiteSpace(acceptUrl))
            {
                TempData["ToastError"] = "No se pudo crear un enlace público seguro para la invitación.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var result = await _journeyService.InviteAsync(
                id,
                userId,
                model,
                token,
                acceptUrl,
                cancellationToken);

            if (result.Succeeded)
            {
                TempData["ToastSuccess"] = "Invitación enviada. Vence en 7 días.";
            }
            else if (result.Status == SharedJourneyOperationStatus.Forbidden)
            {
                return Forbid();
            }
            else if (result.Status == SharedJourneyOperationStatus.NotFound)
            {
                return NotFound();
            }
            else
            {
                TempData["ToastError"] = result.ErrorMessage ?? "No fue posible enviar la invitación.";
            }
        }
        else
        {
            TempData["ToastError"] = "Revisa el correo y el rol seleccionados.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeMemberRole(
        int id,
        Guid memberUserId,
        SharedJourneyRole role,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _journeyService.ChangeMemberRoleAsync(
            id,
            userId,
            memberUserId,
            role,
            cancellationToken);

        return HandleJourneyMutation(result, id, "Rol del participante actualizado.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RevokeInvitation(
        int id,
        int invitationId,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _journeyService.RevokeInvitationAsync(
            id,
            userId,
            invitationId,
            cancellationToken);
        return HandleJourneyMutation(result, id, "Invitación revocada.");
    }

    [HttpGet]
    public IActionResult Accept(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return BadRequest();
        }

        return View(new AcceptJourneyInvitationViewModel { Token = token });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(
        AcceptJourneyInvitationViewModel model,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _journeyService.AcceptInvitationAsync(userId, model.Token, cancellationToken);
        if (result.Status == SharedJourneyOperationStatus.Forbidden)
        {
            return Forbid();
        }

        if (result.Status == SharedJourneyOperationStatus.NotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded || !result.SharedJourneyId.HasValue)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "La invitación no pudo aceptarse.");
            return View(model);
        }

        TempData["ToastSuccess"] = "Te uniste al recorrido compartido.";
        return RedirectToAction(nameof(Details), new { id = result.SharedJourneyId.Value });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(
        AcceptJourneyInvitationViewModel model,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _journeyService.RejectInvitationAsync(userId, model.Token, cancellationToken);
        if (result.Status == SharedJourneyOperationStatus.Forbidden)
        {
            return Forbid();
        }

        if (result.Status == SharedJourneyOperationStatus.NotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            TempData["ToastError"] = result.ErrorMessage ?? "La invitación no pudo rechazarse.";
        }
        else
        {
            TempData["ToastSuccess"] = "Invitación rechazada.";
        }

        return RedirectToAction(nameof(Index));
    }

    private IActionResult HandleJourneyMutation(
        SharedJourneyOperationResult result,
        int journeyId,
        string successMessage)
    {
        if (result.Status == SharedJourneyOperationStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == SharedJourneyOperationStatus.Forbidden)
        {
            return Forbid();
        }

        if (result.Succeeded)
        {
            TempData["ToastSuccess"] = successMessage;
        }
        else
        {
            TempData["ToastError"] = result.ErrorMessage ?? "No fue posible completar la operación.";
        }

        return RedirectToAction(nameof(Details), new { id = journeyId });
    }

    private string? BuildSafePublicUrl(string? relativeUrl)
    {
        if (string.IsNullOrWhiteSpace(relativeUrl))
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(_identityPolicy.PublicBaseUrl) &&
            Uri.TryCreate(_identityPolicy.PublicBaseUrl, UriKind.Absolute, out var configuredBase) &&
            (configuredBase.Scheme == Uri.UriSchemeHttps || _environment.IsDevelopment()))
        {
            return new Uri(configuredBase, relativeUrl).ToString();
        }

        if (_environment.IsDevelopment())
        {
            return $"{Request.Scheme}://{Request.Host}{relativeUrl}";
        }

        _logger.LogError(
            "IdentityPolicy:PublicBaseUrl no está configurado; no se genera el enlace de invitación.");
        return null;
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out userId);
    }
}
