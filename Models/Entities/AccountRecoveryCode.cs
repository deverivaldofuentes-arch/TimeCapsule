namespace TimeCapsule.Models.Entities;

/// <summary>
/// Código de recuperación almacenado como hash, que puede reservarse, consumirse o revocarse.
/// </summary>
public sealed class AccountRecoveryCode
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string CodeHash { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public Guid? ReservedByRequestId { get; set; }

    public DateTimeOffset? ConsumedAt { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }

    /// <summary>
    /// Token de concurrencia optimista para detectar modificaciones simultáneas del código.
    /// </summary>
    public Guid Version { get; set; } = Guid.NewGuid();

    public ApplicationUser User { get; set; } = null!;

    public AccountRecoveryRequest? ReservedByRequest { get; set; }
}
