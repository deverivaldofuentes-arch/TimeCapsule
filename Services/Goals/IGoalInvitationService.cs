using TimeCapsule.Models.ViewModels.Goals;
using TimeCapsule.Models.ViewModels.Users;

namespace TimeCapsule.Services.Goals;

public sealed record GoalInvitationOperationResult(
    GoalOperationStatus Status,
    string? ErrorMessage = null,
    int? GoalId = null,
    IReadOnlyList<Guid>? InvitationIds = null)
{
    public bool Succeeded => Status == GoalOperationStatus.Succeeded;

    public static GoalInvitationOperationResult Ok(
        int? goalId = null,
        IReadOnlyList<Guid>? invitationIds = null) =>
        new(GoalOperationStatus.Succeeded, GoalId: goalId, InvitationIds: invitationIds);

    public static GoalInvitationOperationResult NotFound() =>
        new(GoalOperationStatus.NotFound, "El objetivo o la invitación solicitada no existe.");

    public static GoalInvitationOperationResult Forbidden() =>
        new(GoalOperationStatus.Forbidden, "No tienes permisos para realizar esta operación.");

    public static GoalInvitationOperationResult ValidationFailed(string message) =>
        new(GoalOperationStatus.ValidationFailed, message);

    public static GoalInvitationOperationResult Conflict(string message) =>
        new(GoalOperationStatus.Conflict, message);
}

public interface IGoalInvitationService
{
    Task<IReadOnlyList<RegisteredUserSearchItemViewModel>> SearchUsersAsync(
        Guid currentUserId,
        string? query,
        CancellationToken cancellationToken = default);

    Task<GoalFetchResult<IReadOnlyList<RegisteredUserSearchItemViewModel>>> GetAvailableUsersAsync(
        int goalId,
        Guid currentUserId,
        string? query,
        CancellationToken cancellationToken = default);

    Task<GoalInvitationOperationResult> InviteUsersAsync(
        int goalId,
        Guid currentUserId,
        CreateGoalInvitationsViewModel model,
        CancellationToken cancellationToken = default);

    Task<GoalFetchResult<IReadOnlyList<GoalInvitationViewModel>>> GetGoalInvitationsAsync(
        int goalId,
        Guid currentUserId,
        CancellationToken cancellationToken = default);

    Task<GoalFetchResult<IReadOnlyList<GoalParticipantViewModel>>> GetGoalParticipantsAsync(
        int goalId,
        Guid currentUserId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GoalInvitationViewModel>> GetMyInvitationsAsync(
        Guid currentUserId,
        CancellationToken cancellationToken = default);

    Task<GoalInvitationOperationResult> AcceptAsync(
        Guid invitationId,
        Guid currentUserId,
        CancellationToken cancellationToken = default);

    Task<GoalInvitationOperationResult> RejectAsync(
        Guid invitationId,
        Guid currentUserId,
        CancellationToken cancellationToken = default);

    Task<GoalInvitationOperationResult> RevokeAsync(
        Guid invitationId,
        Guid currentUserId,
        CancellationToken cancellationToken = default);
}
