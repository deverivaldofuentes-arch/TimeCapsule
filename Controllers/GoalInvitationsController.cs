using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TimeCapsule.Models.ViewModels.Goals;
using TimeCapsule.Services.Goals;

namespace TimeCapsule.Controllers;

[Authorize]
[ApiController]
[Route("api")]
public sealed class GoalInvitationsController : ControllerBase
{
    private readonly IGoalInvitationService _invitationService;

    public GoalInvitationsController(IGoalInvitationService invitationService)
    {
        _invitationService = invitationService;
    }

    [HttpGet("goals/{id:int}/available-users")]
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
