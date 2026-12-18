using Microsoft.EntityFrameworkCore;
using TimeCapsule.Data;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Services.Goals;

/// <summary>
/// Capacidades autorizadas sobre un objetivo concreto para el usuario actual.
/// </summary>
public sealed record GoalPermissions(
    bool CanView,
    bool CanEdit,
    bool CanUpdateProgress,
    bool CanChangeStatus,
    bool CanDelete,
    SharedJourneyRole? JourneyRole)
{
    /// <summary>
    /// Ejecuta la operación new con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="false">Entrada utilizada por new.</param>
    /// <param name="null">Entrada utilizada por new.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static GoalPermissions None { get; } = new(false, false, false, false, false, null);
}

/// <summary>
/// Evalúa en el servidor los permisos por recurso sobre objetivos personales y compartidos.
/// </summary>
public sealed class GoalAuthorizationService
{
    private readonly ApplicationDbContext _db;

    public GoalAuthorizationService(ApplicationDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Ejecuta la operación GetPermissionsForGoalAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="goalOwnerId">Entrada utilizada por GetPermissionsForGoalAsync.</param>
    /// <param name="sharedJourneyId">Entrada utilizada por GetPermissionsForGoalAsync.</param>
    /// <param name="currentUserId">Entrada utilizada por GetPermissionsForGoalAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetPermissionsForGoalAsync.</param>
    /// <param name="null">Entrada utilizada por GetPermissionsForGoalAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    /// <summary>
    /// Ejecuta la operación GetPermissionsForGoalAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="goalOwnerId">Entrada utilizada por GetPermissionsForGoalAsync.</param>
    /// <param name="sharedJourneyId">Entrada utilizada por GetPermissionsForGoalAsync.</param>
    /// <param name="currentUserId">Entrada utilizada por GetPermissionsForGoalAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetPermissionsForGoalAsync.</param>
    /// <param name="null">Entrada utilizada por GetPermissionsForGoalAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<GoalPermissions> GetPermissionsForGoalAsync(
        Guid goalOwnerId,
        int? sharedJourneyId,
        Guid currentUserId,
        CancellationToken cancellationToken = default,
        int? goalId = null)
    {
        if (sharedJourneyId is null)
        {
            var isPersonalOwner = goalOwnerId == currentUserId;
            return isPersonalOwner
                ? new GoalPermissions(true, true, true, true, true, null)
                : GoalPermissions.None;
        }

        var role = await _db.SharedJourneyMembers
            .AsNoTracking()
            .Where(m => m.SharedJourneyId == sharedJourneyId.Value && m.UserId == currentUserId)
            .Select(m => (SharedJourneyRole?)m.Role)
            .SingleOrDefaultAsync(cancellationToken);

        if (role is not null)
        {
            return role switch
            {
                SharedJourneyRole.Owner => new GoalPermissions(true, true, true, true, true, SharedJourneyRole.Owner),
                SharedJourneyRole.Editor => new GoalPermissions(true, true, true, true, false, SharedJourneyRole.Editor),
                SharedJourneyRole.Reader => new GoalPermissions(true, false, false, false, false, SharedJourneyRole.Reader),
                _ => GoalPermissions.None
            };
        }

        GoalParticipantRole? participantRole = null;
        if (goalId.HasValue)
        {
            participantRole = await _db.GoalParticipants
                .AsNoTracking()
                .Where(p => p.GoalId == goalId.Value && p.UserId == currentUserId)
                .Select(p => (GoalParticipantRole?)p.Role)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return participantRole switch
        {
            GoalParticipantRole.Owner => new GoalPermissions(true, true, true, true, true, null),
            GoalParticipantRole.Editor => new GoalPermissions(true, true, true, true, false, null),
            GoalParticipantRole.Reader => new GoalPermissions(true, false, false, false, false, null),
            _ => GoalPermissions.None
        };
    }

    /// <summary>
    /// Ejecuta la operación CanCreateInSharedJourneyAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="JourneyExists">Entrada utilizada por CanCreateInSharedJourneyAsync.</param>
    /// <param name="IsMember">Entrada utilizada por CanCreateInSharedJourneyAsync.</param>
    /// <param name="IsArchived">Entrada utilizada por CanCreateInSharedJourneyAsync.</param>
    /// <param name="sharedJourneyId">Entrada utilizada por CanCreateInSharedJourneyAsync.</param>
    /// <param name="currentUserId">Entrada utilizada por CanCreateInSharedJourneyAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por CanCreateInSharedJourneyAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    /// <summary>
    /// Ejecuta la operación CanCreateInSharedJourneyAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="JourneyExists">Entrada utilizada por CanCreateInSharedJourneyAsync.</param>
    /// <param name="IsMember">Entrada utilizada por CanCreateInSharedJourneyAsync.</param>
    /// <param name="IsArchived">Entrada utilizada por CanCreateInSharedJourneyAsync.</param>
    /// <param name="sharedJourneyId">Entrada utilizada por CanCreateInSharedJourneyAsync.</param>
    /// <param name="currentUserId">Entrada utilizada por CanCreateInSharedJourneyAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por CanCreateInSharedJourneyAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<(bool JourneyExists, bool IsMember, bool IsArchived, bool CanCreate)> CanCreateInSharedJourneyAsync(
        int sharedJourneyId,
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        var journeyInfo = await _db.SharedJourneys
            .AsNoTracking()
            .Where(j => j.Id == sharedJourneyId)
            .Select(j => new
            {
                j.IsArchived,
                Role = j.Members
                    .Where(m => m.UserId == currentUserId)
                    .Select(m => (SharedJourneyRole?)m.Role)
                    .SingleOrDefault()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (journeyInfo is null)
        {
            return (false, false, false, false);
        }

        var isMember = journeyInfo.Role.HasValue;
        var canCreate = !journeyInfo.IsArchived &&
            journeyInfo.Role is SharedJourneyRole.Owner or SharedJourneyRole.Editor;

        return (true, isMember, journeyInfo.IsArchived, canCreate);
    }
}
