using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.Milestones;
using TimeCapsule.Services.Goals;

namespace TimeCapsule.Services.Milestones;

public sealed record MilestoneOperationResult(
    GoalOperationStatus Status,
    int? MilestoneId = null,
    int? GoalId = null,
    string? ErrorField = null,
    string? ErrorMessage = null)
{
    public bool Succeeded => Status == GoalOperationStatus.Succeeded;

    public static MilestoneOperationResult Ok(int milestoneId, int goalId) =>
        new(GoalOperationStatus.Succeeded, milestoneId, goalId);

    public static MilestoneOperationResult NotFound(string? message = null) =>
        new(GoalOperationStatus.NotFound, ErrorMessage: message ?? "El hito o el objetivo solicitado no existe.");

    public static MilestoneOperationResult Forbidden(string? message = null) =>
        new(GoalOperationStatus.Forbidden, ErrorMessage: message ?? "No tienes permisos para realizar esta operación.");

    public static MilestoneOperationResult ValidationFailed(string message, string? field = null, int? goalId = null) =>
        new(GoalOperationStatus.ValidationFailed, GoalId: goalId, ErrorField: field, ErrorMessage: message);

    public static MilestoneOperationResult Conflict(string message, int? milestoneId = null, int? goalId = null) =>
        new(GoalOperationStatus.Conflict, milestoneId, goalId, ErrorMessage: message);
}

public interface IMilestoneService
{
    Task<GoalFetchResult<CreateMilestoneViewModel>> GetCreateContextAsync(
        int goalId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<MilestoneOperationResult> CreateMilestoneAsync(
        Guid userId,
        CreateMilestoneViewModel model,
        CancellationToken cancellationToken = default);

    Task<GoalFetchResult<MilestoneDetailsViewModel>> GetMilestoneDetailsAsync(
        int milestoneId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<GoalFetchResult<EditMilestoneViewModel>> GetMilestoneForEditAsync(
        int milestoneId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<MilestoneOperationResult> UpdateMilestoneAsync(
        int milestoneId,
        Guid userId,
        EditMilestoneViewModel model,
        CancellationToken cancellationToken = default);

    Task<MilestoneOperationResult> ChangeStatusAsync(
        int milestoneId,
        Guid userId,
        MilestoneStatus newStatus,
        long? expectedUpdatedAtTicks,
        CancellationToken cancellationToken = default);

    Task<GoalFetchResult<DeleteMilestoneViewModel>> GetMilestoneForDeleteAsync(
        int milestoneId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<MilestoneOperationResult> DeleteMilestoneAsync(
        int milestoneId,
        Guid userId,
        long? expectedUpdatedAtTicks,
        CancellationToken cancellationToken = default);
}
