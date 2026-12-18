using TimeCapsule.Models.ViewModels.Journal;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Services.Journal;

public sealed record MemoryBookOperationResult(
    bool Succeeded,
    string? ErrorMessage = null,
    int? BookId = null);

public interface IMemoryBookService
{
    Task<IReadOnlyList<MemoryBookListItemViewModel>> GetIndexAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<MemoryBookOperationResult> CreateAsync(
        Guid userId,
        MemoryBookFormViewModel model,
        CancellationToken cancellationToken = default);

    Task<MemoryBookFormViewModel?> GetForEditAsync(
        int bookId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<MemoryBookOperationResult> UpdateAsync(
        int bookId,
        Guid userId,
        MemoryBookFormViewModel model,
        CancellationToken cancellationToken = default);

    Task<MemoryBookOperationResult> SetCoverAsync(
        int bookId,
        Guid ownerUserId,
        Guid imageId,
        CancellationToken cancellationToken = default);

    Task<MemoryBookOperationResult> RemoveCoverAsync(
        int bookId,
        Guid ownerUserId,
        CancellationToken cancellationToken = default);
}
