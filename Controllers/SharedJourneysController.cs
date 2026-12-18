using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.SharedJourneys;
using TimeCapsule.Services.SharedJourneys;

namespace TimeCapsule.Controllers;

[Authorize]
/// <summary>
/// Controlador MVC que expone las operaciones HTTP del ámbito shared journeys y traduce los datos y resultados a vistas, redirecciones o respuestas HTTP.
/// </summary>
public sealed class SharedJourneysController : Controller
{
    private readonly ISharedJourneyService _journeyService;

    /// <summary>
    /// Ejecuta la operación SharedJourneysController con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="journeyService">Entrada utilizada por SharedJourneysController.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public SharedJourneysController(ISharedJourneyService journeyService)
    {
        _journeyService = journeyService;
    }

    [HttpGet]
    /// <summary>
    /// Obtiene y presenta la vista o colección principal. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="cancellationToken">Entrada utilizada por Index.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        return View(await _journeyService.GetIndexAsync(userId, cancellationToken));
    }

    [HttpGet]
    /// <summary>
    /// Crea una entidad a partir de la entrada recibida o prepara el modelo de creación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public IActionResult Create() => View(new CreateSharedJourneyViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Crea una entidad a partir de la entrada recibida o prepara el modelo de creación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="model">Entrada utilizada por Create.</param>
    /// <param name="cancellationToken">Entrada utilizada por Create.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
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
    /// <summary>
    /// Obtiene y presenta los datos detallados de la entidad solicitada. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por Details.</param>
    /// <param name="cancellationToken">Entrada utilizada por Details.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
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
    /// <summary>
    /// Valida y crea invitaciones para los destinatarios indicados. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por Invite.</param>
    /// <param name="model">Entrada utilizada por Invite.</param>
    /// <param name="cancellationToken">Entrada utilizada por Invite.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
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
            var result = await _journeyService.InviteAsync(
                id,
                userId,
                model,
                cancellationToken);

            if (result.Succeeded)
            {
                TempData["ToastSuccess"] = "Invitación guardada en la bandeja local de la cuenta. Vence en 7 días.";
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
    /// <summary>
    /// Valida y modifica el rol de un miembro del viaje compartido. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por ChangeMemberRole.</param>
    /// <param name="memberUserId">Entrada utilizada por ChangeMemberRole.</param>
    /// <param name="role">Entrada utilizada por ChangeMemberRole.</param>
    /// <param name="cancellationToken">Entrada utilizada por ChangeMemberRole.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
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
    /// <summary>
    /// Revoca la invitación indicada y actualiza su estado. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por RevokeInvitation.</param>
    /// <param name="invitationId">Entrada utilizada por RevokeInvitation.</param>
    /// <param name="cancellationToken">Entrada utilizada por RevokeInvitation.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Acepta una invitación válida y actualiza la participación correspondiente. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="invitationId">Entrada utilizada por Accept.</param>
    /// <param name="cancellationToken">Entrada utilizada por Accept.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Accept(
        int invitationId,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _journeyService.AcceptInvitationAsync(userId, invitationId, cancellationToken);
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
            TempData["ToastError"] = result.ErrorMessage ?? "La invitación no pudo aceptarse.";
            return RedirectToAction(nameof(Index));
        }

        TempData["ToastSuccess"] = "Te uniste al recorrido compartido.";
        return RedirectToAction(nameof(Details), new { id = result.SharedJourneyId.Value });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Rechaza la solicitud y registra el estado requerido. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="invitationId">Entrada utilizada por Reject.</param>
    /// <param name="cancellationToken">Entrada utilizada por Reject.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Reject(
        int invitationId,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _journeyService.RejectInvitationAsync(userId, invitationId, cancellationToken);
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

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out userId);
    }
}
