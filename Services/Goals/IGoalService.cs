using Microsoft.AspNetCore.Mvc.Rendering;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.Goals;

namespace TimeCapsule.Services.Goals;

public enum GoalOperationStatus
{
    Succeeded = 0,
    NotFound = 1,
    Forbidden = 2,
    ValidationFailed = 3,
    Conflict = 4
}

public sealed record GoalOperationResult(
    GoalOperationStatus Status,
    int? GoalId = null,
    string? ErrorField = null,
    string? ErrorMessage = null)
{
    public bool Succeeded => Status == GoalOperationStatus.Succeeded;

    public static GoalOperationResult Ok(int? goalId = null) =>
        new(GoalOperationStatus.Succeeded, goalId);

    public static GoalOperationResult NotFound(string? message = null) =>
        new(GoalOperationStatus.NotFound, ErrorMessage: message ?? "El objetivo solicitado no existe.");

    public static GoalOperationResult Forbidden(string? message = null) =>
        new(GoalOperationStatus.Forbidden, ErrorMessage: message ?? "No tienes permisos para realizar esta operación.");

    public static GoalOperationResult ValidationFailed(string message, string? field = null) =>
        new(GoalOperationStatus.ValidationFailed, ErrorField: field, ErrorMessage: message);

    public static GoalOperationResult Conflict(string message) =>
        new(GoalOperationStatus.Conflict, ErrorMessage: message);
}

public sealed record GoalFetchResult<T>(GoalOperationStatus Status, T? Data = default, string? ErrorMessage = null)
{
    public bool Succeeded => Status == GoalOperationStatus.Succeeded;
}

public interface IGoalService
{
    Task<GoalListViewModel> GetGoalsAsync(
        Guid userId,
        GoalListFilterViewModel filter,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SelectListItem>> GetWritableSharedJourneysAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<GoalOperationResult> CreateGoalAsync(
        Guid userId,
        CreateGoalViewModel model,
        CancellationToken cancellationToken = default);

    Task<GoalFetchResult<GoalDetailsViewModel>> GetGoalDetailsAsync(
        int goalId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<GoalFetchResult<EditGoalViewModel>> GetGoalForEditAsync(
        int goalId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<GoalOperationResult> UpdateGoalAsync(
        int goalId,
        Guid userId,
        EditGoalViewModel model,
        CancellationToken cancellationToken = default);

    Task<GoalOperationResult> UpdateProgressAsync(
        int goalId,
        Guid userId,
        int progress,
        long? expectedUpdatedAtTicks,
        CancellationToken cancellationToken = default);

    Task<GoalOperationResult> ChangeStatusAsync(
        int goalId,
        Guid userId,
        GoalStatus newStatus,
        long? expectedUpdatedAtTicks,
        CancellationToken cancellationToken = default);

    Task<GoalOperationResult> ChangeProgressModeAsync(
        int goalId,
        Guid userId,
        GoalProgressMode newMode,
        long? expectedUpdatedAtTicks,
        CancellationToken cancellationToken = default);

    Task<GoalFetchResult<DeleteGoalViewModel>> GetGoalForDeleteAsync(
        int goalId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<GoalOperationResult> DeleteGoalAsync(
        int goalId,
        Guid userId,
        CancellationToken cancellationToken = default);
}
