using TimeCapsule.Models.ViewModels.TimeCapsules;

namespace TimeCapsule.Services.TimeCapsules;

public enum TimeCapsuleOperationStatus
{
    Succeeded,
    NotFound,
    Forbidden,
    ValidationFailed
}

public sealed record TimeCapsuleOperationResult(
    TimeCapsuleOperationStatus Status,
    int? CapsuleId = null,
    string? ErrorMessage = null)
{
    public bool Succeeded => Status == TimeCapsuleOperationStatus.Succeeded;
}

public sealed record TimeCapsuleFetchResult<T>(
    TimeCapsuleOperationStatus Status,
    T? Data = default)
{
    public bool Succeeded => Status == TimeCapsuleOperationStatus.Succeeded;
}

public interface ITimeCapsuleService
{
    Task<TimeCapsuleIndexViewModel> GetIndexAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<TimeCapsuleFormViewModel> GetCreateModelAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<TimeCapsuleOperationResult> CreateAsync(
        Guid userId,
        TimeCapsuleFormViewModel model,
        CancellationToken cancellationToken = default);

    Task<TimeCapsuleFetchResult<TimeCapsuleDetailsViewModel>> GetDetailsAsync(
        int capsuleId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<TimeCapsuleOperationResult> OpenAsync(
        int capsuleId,
        Guid userId,
        CancellationToken cancellationToken = default);
}
