namespace TimeCapsule.Models.Entities;

/// <summary>
/// Evento de auditoría de una operación de recuperación, con actor, resultado y datos asociados.
/// </summary>
public class AccountRecoveryAuditEvent
{
    public Guid Id { get; set; }

    public Guid? RecoveryRequestId { get; set; }

    public Guid? TargetUserId { get; set; }

    public Guid? ActorUserId { get; set; }

    public string Action { get; set; } = string.Empty;

    public string Outcome { get; set; } = string.Empty;

    public DateTimeOffset OccurredAt { get; set; }

    public string? Details { get; set; }

    public string? IpHash { get; set; }

    public AccountRecoveryRequest? RecoveryRequest { get; set; }

    public ApplicationUser? ActorUser { get; set; }

    public ApplicationUser? TargetUser { get; set; }
}
