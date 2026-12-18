using TimeCapsule.Models.ViewModels.Journal;

namespace TimeCapsule.Services.Journal;

public enum JournalOperationStatus
{
    Succeeded,
    NotFound,
    Forbidden,
    ValidationFailed,
    Conflict
}

public sealed record JournalOperationResult(
    JournalOperationStatus Status,
    int? EntryId = null,
    string? ErrorMessage = null)
{
    public bool Succeeded => Status == JournalOperationStatus.Succeeded;

    public static JournalOperationResult Success(int? entryId = null) =>
        new(JournalOperationStatus.Succeeded, entryId);

    public static JournalOperationResult NotFound() =>
        new(JournalOperationStatus.NotFound);

    public static JournalOperationResult Forbidden() =>
        new(JournalOperationStatus.Forbidden);

    public static JournalOperationResult Invalid(string message) =>
        new(JournalOperationStatus.ValidationFailed, ErrorMessage: message);

    public static JournalOperationResult Conflict(string message) =>
        new(JournalOperationStatus.Conflict, ErrorMessage: message);
}

public sealed record JournalFetchResult<T>(
    JournalOperationStatus Status,
    T? Data = default,
    string? ErrorMessage = null)
{
    public bool Succeeded => Status == JournalOperationStatus.Succeeded;
}

public interface IJournalService
{
    Task<JournalIndexViewModel> GetIndexAsync(
        Guid userId,
        string? search,
        string? tag,
        int page,
        CancellationToken cancellationToken = default);

    Task<JournalEntryFormViewModel> GetCreateModelAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<JournalOperationResult> CreateAsync(
        Guid userId,
        JournalEntryFormViewModel model,
        CancellationToken cancellationToken = default);

    Task<JournalFetchResult<JournalEntryDetailsViewModel>> GetDetailsAsync(
        int entryId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<JournalFetchResult<JournalEntryFormViewModel>> GetEditModelAsync(
        int entryId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<JournalOperationResult> UpdateAsync(
        int entryId,
        Guid userId,
        JournalEntryFormViewModel model,
        CancellationToken cancellationToken = default);

    Task<JournalOperationResult> DeleteAsync(
        int entryId,
        Guid userId,
        long expectedUpdatedAtTicks,
        CancellationToken cancellationToken = default);
}
