using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.Entities;

/// <summary>
/// Invitación enviada para integrarse a un recorrido compartido.
/// </summary>
public class Invitation
{
    public int Id { get; set; }

    public int SharedJourneyId { get; set; }

    public Guid InvitedByUserId { get; set; }

    public string InvitedEmail { get; set; } = string.Empty;

    public Guid? InvitedUserId { get; set; }

    public SharedJourneyRole Role { get; set; }

    public string? TokenHash { get; set; }

    public InvitationStatus Status { get; set; } = InvitationStatus.Pending;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ExpiresAt { get; set; }

    public DateTimeOffset? AcceptedAt { get; set; }

    public SharedJourney SharedJourney { get; set; } = null!;

    public ApplicationUser InvitedByUser { get; set; } = null!;

    public ApplicationUser? InvitedUser { get; set; }
}
