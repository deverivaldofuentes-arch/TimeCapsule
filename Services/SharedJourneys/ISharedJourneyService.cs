using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.SharedJourneys;

namespace TimeCapsule.Services.SharedJourneys;

public enum SharedJourneyOperationStatus
{
    Succeeded,
    NotFound,
    Forbidden,
    ValidationFailed,
    Conflict
}

public sealed record SharedJourneyOperationResult(
    SharedJourneyOperationStatus Status,
    int? SharedJourneyId = null,
    string? ErrorMessage = null)
{
    public bool Succeeded => Status == SharedJourneyOperationStatus.Succeeded;

    public static SharedJourneyOperationResult Success(int? journeyId = null) =>
        new(SharedJourneyOperationStatus.Succeeded, journeyId);

    public static SharedJourneyOperationResult NotFound() =>
        new(SharedJourneyOperationStatus.NotFound);

    public static SharedJourneyOperationResult Forbidden() =>
        new(SharedJourneyOperationStatus.Forbidden);

    public static SharedJourneyOperationResult Invalid(string message) =>
        new(SharedJourneyOperationStatus.ValidationFailed, ErrorMessage: message);

    public static SharedJourneyOperationResult Conflict(string message) =>
        new(SharedJourneyOperationStatus.Conflict, ErrorMessage: message);
}

public sealed record SharedJourneyFetchResult<T>(
    SharedJourneyOperationStatus Status,
    T? Data = default,
    string? ErrorMessage = null)
{
    public bool Succeeded => Status == SharedJourneyOperationStatus.Succeeded;
}

public interface ISharedJourneyService
{
    Task<SharedJourneyIndexViewModel> GetIndexAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<SharedJourneyOperationResult> CreateAsync(
        Guid userId,
        CreateSharedJourneyViewModel model,
        CancellationToken cancellationToken = default);

    Task<SharedJourneyFetchResult<SharedJourneyDetailsViewModel>> GetDetailsAsync(
        int journeyId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<SharedJourneyOperationResult> InviteAsync(
        int journeyId,
        Guid userId,
        InviteSharedJourneyMemberViewModel model,
        string token,
        string acceptUrl,
        CancellationToken cancellationToken = default);

    Task<SharedJourneyOperationResult> ChangeMemberRoleAsync(
        int journeyId,
        Guid userId,
        Guid memberUserId,
        SharedJourneyRole role,
        CancellationToken cancellationToken = default);

    Task<SharedJourneyOperationResult> RevokeInvitationAsync(
        int journeyId,
        Guid userId,
        int invitationId,
        CancellationToken cancellationToken = default);

    Task<SharedJourneyOperationResult> AcceptInvitationAsync(
        Guid userId,
        string token,
        CancellationToken cancellationToken = default);

    Task<SharedJourneyOperationResult> RejectInvitationAsync(
        Guid userId,
        string token,
        CancellationToken cancellationToken = default);
}
