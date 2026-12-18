using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TimeCapsule.Models.ViewModels.Goals;
using TimeCapsule.Services.Goals;

namespace TimeCapsule.Controllers;

[Authorize]
[ApiController]
[Route("api")]
/// <summary>
/// Controlador MVC que expone las operaciones HTTP del ámbito goal invitations y traduce los datos y resultados a vistas, redirecciones o respuestas HTTP.
/// </summary>
public sealed class GoalInvitationsController : ControllerBase
{
    private readonly IGoalInvitationService _invitationService;

    /// <summary>
    /// Ejecuta la operación GoalInvitationsController con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="invitationService">Entrada utilizada por GoalInvitationsController.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public GoalInvitationsController(IGoalInvitationService invitationService)
    {
        _invitationService = invitationService;
    }

    [HttpGet("goals/{id:int}/available-users")]
    /// <summary>
    /// Ejecuta la operación GetAvailableUsers con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por GetAvailableUsers.</param>
    /// <param name="q">Entrada utilizada por GetAvailableUsers.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetAvailableUsers.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> GetAvailableUsers(
        int id,
        [FromQuery] string? q,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _invitationService.GetAvailableUsersAsync(
            id,
            userId,
            q,
            cancellationToken);
        return MapFetch(result);
    }

    [HttpPost("goals/{id:int}/invitations")]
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
        [FromBody] CreateGoalInvitationsViewModel model,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _invitationService.InviteUsersAsync(
            id,
            userId,
            model,
            cancellationToken);
        return MapOperation(result);
    }

    [HttpGet("goals/{id:int}/invitations")]
    /// <summary>
    /// Ejecuta la operación GetGoalInvitations con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por GetGoalInvitations.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetGoalInvitations.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> GetGoalInvitations(
        int id,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _invitationService.GetGoalInvitationsAsync(
            id,
            userId,
            cancellationToken);
        return MapFetch(result);
    }

    [HttpGet("goals/{id:int}/participants")]
    /// <summary>
    /// Ejecuta la operación GetParticipants con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por GetParticipants.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetParticipants.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> GetParticipants(
        int id,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _invitationService.GetGoalParticipantsAsync(
            id,
            userId,
            cancellationToken);
        return MapFetch(result);
    }

    [HttpGet("invitations")]
    /// <summary>
    /// Ejecuta la operación GetMyInvitations con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="cancellationToken">Entrada utilizada por GetMyInvitations.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> GetMyInvitations(
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var invitations = await _invitationService.GetMyInvitationsAsync(
            userId,
            cancellationToken);
        return Ok(invitations);
    }

    [HttpPost("invitations/{id:guid}/accept")]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Acepta una invitación válida y actualiza la participación correspondiente. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por Accept.</param>
    /// <param name="cancellationToken">Entrada utilizada por Accept.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Accept(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _invitationService.AcceptAsync(
            id,
            userId,
            cancellationToken);
        return MapOperation(result);
    }

    [HttpPost("invitations/{id:guid}/reject")]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Rechaza la solicitud y registra el estado requerido. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por Reject.</param>
    /// <param name="cancellationToken">Entrada utilizada por Reject.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Reject(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _invitationService.RejectAsync(
            id,
            userId,
            cancellationToken);
        return MapOperation(result);
    }

    [HttpPost("invitations/{id:guid}/revoke")]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Revoca la invitación o participación indicada. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por Revoke.</param>
    /// <param name="cancellationToken">Entrada utilizada por Revoke.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Revoke(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var result = await _invitationService.RevokeAsync(
            id,
            userId,
            cancellationToken);
        return MapOperation(result);
    }

    private IActionResult MapOperation(GoalInvitationOperationResult result)
    {
        return result.Status switch
        {
            GoalOperationStatus.Succeeded => Ok(new
            {
                success = true,
                goalId = result.GoalId,
                invitationIds = result.InvitationIds
            }),
            GoalOperationStatus.NotFound => NotFound(new { error = result.ErrorMessage }),
            GoalOperationStatus.Forbidden => StatusCode(403, new { error = result.ErrorMessage }),
            GoalOperationStatus.ValidationFailed => BadRequest(new { error = result.ErrorMessage }),
            GoalOperationStatus.Conflict => Conflict(new { error = result.ErrorMessage }),
            _ => BadRequest(new { error = result.ErrorMessage })
        };
    }

    private IActionResult MapFetch<T>(GoalFetchResult<T> result)
    {
        return result.Status switch
        {
            GoalOperationStatus.Succeeded => Ok(result.Data),
            GoalOperationStatus.NotFound => NotFound(),
            GoalOperationStatus.Forbidden => StatusCode(403, new
            {
                error = "No tienes permisos para consultar este recurso."
            }),
            GoalOperationStatus.ValidationFailed => BadRequest(new
            {
                error = "El objetivo no permite esta operación."
            }),
            _ => BadRequest()
        };
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out userId);
    }
}
