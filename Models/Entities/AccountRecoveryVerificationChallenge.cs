namespace TimeCapsule.Models.Entities;

/// <summary>
/// Desafío de verificación telefónica asociado a una solicitud de recuperación.
/// </summary>
public sealed class AccountRecoveryVerificationChallenge
{
    public Guid Id { get; set; }

    public Guid RecoveryRequestId { get; set; }

    public string CodeHash { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public int FailedAttempts { get; set; }

    public DateTimeOffset? ConsumedAt { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }

    public Guid? CreatedByAdminUserId { get; set; }

    public DateTimeOffset? DeliveredAt { get; set; }

    public Guid? DeliveredByAdminUserId { get; set; }

    /// <summary>
    /// Token de concurrencia optimista para detectar modificaciones simultáneas del desafío.
    /// </summary>
    public Guid Version { get; set; } = Guid.NewGuid();

    public AccountRecoveryRequest RecoveryRequest { get; set; } = null!;

    public ApplicationUser? CreatedByAdminUser { get; set; }

    public ApplicationUser? DeliveredByAdminUser { get; set; }
}
