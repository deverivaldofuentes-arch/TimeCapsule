using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TimeCapsule.Services.Goals;

namespace TimeCapsule.Controllers;

[Authorize]
[ApiController]
[Route("api/users")]
public sealed class UsersApiController : ControllerBase
{
    private readonly IGoalInvitationService _invitationService;

    public UsersApiController(IGoalInvitationService invitationService)
    {
        _invitationService = invitationService;
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? q,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Challenge();
        }

        var users = await _invitationService.SearchUsersAsync(
            userId,
            q,
            cancellationToken);
        return Ok(users);
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out userId);
    }
}
