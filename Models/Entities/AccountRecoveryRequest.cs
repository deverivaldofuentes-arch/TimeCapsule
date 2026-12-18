using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.Entities;

/// <summary>
/// Solicitud humana de recuperación, sin almacenar teléfonos, tokens ni contraseñas en texto plano.
/// </summary>
public class AccountRecoveryRequest
{
    public Guid Id { get; set; }

    public Guid? RequestedUserId { get; set; }

    public string IdentifierHash { get; set; } = string.Empty;

    public AccountRecoveryRequestKind RequestKind { get; set; } =
        AccountRecoveryRequestKind.PasswordRecovery;

    public AccountRecoveryStatus Status { get; set; } =
        AccountRecoveryStatus.Pending;

    public DateTimeOffset RequestedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public Guid? AssignedAdminUserId { get; set; }

    public Guid? ReviewedByAdminUserId { get; set; }

    public DateTimeOffset? ApprovedAt { get; set; }

    public DateTimeOffset? RejectedAt { get; set; }

    public string? RejectionReason { get; set; }

    public string? ReviewJustification { get; set; }

    public string? TokenHash { get; set; }

    public DateTimeOffset? TokenExpiresAt { get; set; }

    public DateTimeOffset? TokenUsedAt { get; set; }

    public string? PasswordResetAuthorizationHash { get; set; }

    public DateTimeOffset? PasswordResetAuthorizationExpiresAt { get; set; }

    public DateTimeOffset? PhoneProofVerifiedAt { get; set; }

    /// <summary>
    /// Token de concurrencia optimista para detectar modificaciones simultáneas de la solicitud.
    /// </summary>
    public Guid Version { get; set; } = Guid.NewGuid();

    public WhatsAppDeliveryStatus WhatsAppDeliveryStatus { get; set; } =
        WhatsAppDeliveryStatus.Pending;

    public DateTimeOffset? WhatsAppSentAt { get; set; }

    public string? WhatsAppProviderMessageId { get; set; }

    public string? WhatsAppFailureCode { get; set; }

    public string? WhatsAppFailureMessage { get; set; }

    public ApplicationUser? RequestedUser { get; set; }

    public ApplicationUser? AssignedAdminUser { get; set; }

    public ApplicationUser? ReviewedByAdminUser { get; set; }

    public ICollection<AccountRecoveryCode> RecoveryCodes { get; set; } =
        new List<AccountRecoveryCode>();

    public ICollection<AccountRecoveryVerificationChallenge> VerificationChallenges { get; set; } =
        new List<AccountRecoveryVerificationChallenge>();

    public ICollection<AccountRecoveryAuditEvent> AuditEvents { get; set; } =
        new List<AccountRecoveryAuditEvent>();
}
