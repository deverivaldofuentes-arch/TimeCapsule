using Microsoft.AspNetCore.Identity;
using TimeCapsule.Models.Entities;

namespace TimeCapsule.Services.Identity;

/// <summary>
/// Tipo de contrato usado para representar datos o estados compartidos por el servicio y sus consumidores.
/// </summary>
public sealed record AccountRecoveryOperationResult(
    bool Succeeded,
    string? ErrorMessage = null,
    Guid? RequestId = null,
    string? ContinuationCredential = null,
    IReadOnlyList<string>? RecoveryCodes = null,
    IReadOnlyList<IdentityError>? IdentityErrors = null,
    string? Email = null);

/// <summary>
/// Tipo de contrato usado para representar datos o estados compartidos por el servicio y sus consumidores.
/// </summary>
public sealed record AccountRecoveryPasswordResetContext(
    string Email,
    DateTimeOffset ExpiresAt);

/// <summary>
/// Interfaz que define el contrato público de operaciones y resultados del componente, incluyendo estados de éxito, validación, conflicto, ausencia y autorización.
/// </summary>
public interface IAccountRecoveryService
{
    Task<int> ExpireExpiredRequestsAsync(CancellationToken cancellationToken = default);

    Task<AccountRecoveryOperationResult> RequestAsync(
        string identifier,
        string phoneNumber,
        string recoveryCode,
        string ipHash,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación RequestCodeRenewalAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="identifier">Entrada exigida por el contrato de RequestCodeRenewalAsync.</param>
    /// <param name="phoneNumber">Entrada exigida por el contrato de RequestCodeRenewalAsync.</param>
    /// <param name="ipHash">Entrada exigida por el contrato de RequestCodeRenewalAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de RequestCodeRenewalAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<AccountRecoveryOperationResult> RequestCodeRenewalAsync(
        string identifier,
        string phoneNumber,
        string ipHash,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación ApproveAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="requestId">Entrada exigida por el contrato de ApproveAsync.</param>
    /// <param name="adminUserId">Entrada exigida por el contrato de ApproveAsync.</param>
    /// <param name="justification">Entrada exigida por el contrato de ApproveAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de ApproveAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<AccountRecoveryOperationResult> ApproveAsync(
        Guid requestId,
        Guid adminUserId,
        string justification,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación RejectAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="requestId">Entrada exigida por el contrato de RejectAsync.</param>
    /// <param name="adminUserId">Entrada exigida por el contrato de RejectAsync.</param>
    /// <param name="reason">Entrada exigida por el contrato de RejectAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de RejectAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<AccountRecoveryOperationResult> RejectAsync(
        Guid requestId,
        Guid adminUserId,
        string reason,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación MarkForManualReviewAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="requestId">Entrada exigida por el contrato de MarkForManualReviewAsync.</param>
    /// <param name="adminUserId">Entrada exigida por el contrato de MarkForManualReviewAsync.</param>
    /// <param name="justification">Entrada exigida por el contrato de MarkForManualReviewAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de MarkForManualReviewAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<AccountRecoveryOperationResult> MarkForManualReviewAsync(
        Guid requestId,
        Guid adminUserId,
        string justification,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación ApproveCodeRenewalAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="requestId">Entrada exigida por el contrato de ApproveCodeRenewalAsync.</param>
    /// <param name="adminUserId">Entrada exigida por el contrato de ApproveCodeRenewalAsync.</param>
    /// <param name="justification">Entrada exigida por el contrato de ApproveCodeRenewalAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de ApproveCodeRenewalAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<AccountRecoveryOperationResult> ApproveCodeRenewalAsync(
        Guid requestId,
        Guid adminUserId,
        string justification,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación MarkSecretDeliveredAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="requestId">Entrada exigida por el contrato de MarkSecretDeliveredAsync.</param>
    /// <param name="adminUserId">Entrada exigida por el contrato de MarkSecretDeliveredAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de MarkSecretDeliveredAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<AccountRecoveryOperationResult> MarkSecretDeliveredAsync(
        Guid requestId,
        Guid adminUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación GetPasswordResetContextAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="authorization">Entrada exigida por el contrato de GetPasswordResetContextAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de GetPasswordResetContextAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<AccountRecoveryPasswordResetContext?> GetPasswordResetContextAsync(
        string authorization,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación ResetPasswordAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="authorization">Entrada exigida por el contrato de ResetPasswordAsync.</param>
    /// <param name="newPassword">Entrada exigida por el contrato de ResetPasswordAsync.</param>
    /// <param name="ipHash">Entrada exigida por el contrato de ResetPasswordAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de ResetPasswordAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<AccountRecoveryOperationResult> ResetPasswordAsync(
        string authorization,
        string newPassword,
        string ipHash,
        CancellationToken cancellationToken = default);
}
