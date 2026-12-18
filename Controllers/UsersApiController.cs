using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TimeCapsule.Services.Goals;

namespace TimeCapsule.Controllers;

[Authorize]
[ApiController]
[Route("api/users")]
/// <summary>
/// Controlador MVC que expone las operaciones HTTP del ámbito users y traduce los datos y resultados a vistas, redirecciones o respuestas HTTP.
/// </summary>
public sealed class UsersApiController : ControllerBase
{
    private readonly IGoalInvitationService _invitationService;

    /// <summary>
    /// Ejecuta la operación UsersApiController con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="invitationService">Entrada utilizada por UsersApiController.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public UsersApiController(IGoalInvitationService invitationService)
    {
        _invitationService = invitationService;
    }

    [HttpGet("search")]
    /// <summary>
    /// Busca coincidencias según los criterios recibidos. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="q">Entrada utilizada por Search.</param>
    /// <param name="cancellationToken">Entrada utilizada por Search.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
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
