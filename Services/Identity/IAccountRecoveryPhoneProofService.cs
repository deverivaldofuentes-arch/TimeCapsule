namespace TimeCapsule.Services.Identity;

/// <summary>
/// Tipo de contrato usado para representar datos o estados compartidos por el servicio y sus consumidores.
/// </summary>
public sealed record AccountRecoveryPhoneProofResult(
    bool Succeeded,
    string? ErrorMessage = null,
    Guid? ChallengeId = null,
    string? VerificationCode = null,
    DateTimeOffset? ExpiresAt = null,
    string? PasswordResetAuthorization = null,
    DateTimeOffset? PasswordResetAuthorizationExpiresAt = null);

/// <summary>
/// Interfaz que define el contrato público de operaciones y resultados del componente, incluyendo estados de éxito, validación, conflicto, ausencia y autorización.
/// </summary>
public interface IAccountRecoveryPhoneProofService
{
    Task<AccountRecoveryPhoneProofResult> IssueAsync(
        Guid requestId,
        Guid adminUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación MarkDeliveredAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="requestId">Entrada exigida por el contrato de MarkDeliveredAsync.</param>
    /// <param name="challengeId">Entrada exigida por el contrato de MarkDeliveredAsync.</param>
    /// <param name="adminUserId">Entrada exigida por el contrato de MarkDeliveredAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de MarkDeliveredAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<AccountRecoveryPhoneProofResult> MarkDeliveredAsync(
        Guid requestId,
        Guid challengeId,
        Guid adminUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación VerifyAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="requestId">Entrada exigida por el contrato de VerifyAsync.</param>
    /// <param name="continuationCredential">Entrada exigida por el contrato de VerifyAsync.</param>
    /// <param name="verificationCode">Entrada exigida por el contrato de VerifyAsync.</param>
    /// <param name="ipHash">Entrada exigida por el contrato de VerifyAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de VerifyAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<AccountRecoveryPhoneProofResult> VerifyAsync(
        Guid requestId,
        string continuationCredential,
        string verificationCode,
        string ipHash,
        CancellationToken cancellationToken = default);
}
