using TimeCapsule.Models.Entities;

namespace TimeCapsule.Services.Identity;

public sealed record AccountRecoveryOperationResult(
    bool Succeeded,
    string? ErrorMessage = null,
    Guid? RequestId = null,
    string? ContinuationCredential = null);

public interface IAccountRecoveryService
{
    Task<int> ExpireExpiredRequestsAsync(CancellationToken cancellationToken = default);

    Task<AccountRecoveryOperationResult> RequestAsync(
        string identifier,
        string phoneNumber,
        string recoveryCode,
        string ipHash,
        CancellationToken cancellationToken = default);

    Task<AccountRecoveryOperationResult> ApproveAsync(
        Guid requestId,
        Guid adminUserId,
        string justification,
        CancellationToken cancellationToken = default);

    Task<AccountRecoveryOperationResult> RejectAsync(
        Guid requestId,
        Guid adminUserId,
        string reason,
        CancellationToken cancellationToken = default);

    Task<AccountRecoveryOperationResult> MarkForManualReviewAsync(
        Guid requestId,
        Guid adminUserId,
        string justification,
        CancellationToken cancellationToken = default);

    Task<AccountRecoveryOperationResult> ResetPasswordAsync(
        Guid requestId,
        string continuationCredential,
        string newPassword,
        string ipHash,
        CancellationToken cancellationToken = default);
}
