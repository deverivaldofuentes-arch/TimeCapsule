using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.Entities;

/// <summary>
/// Invitación de un usuario a participar en un objetivo con un rol y vigencia determinados.
/// </summary>
public class GoalInvitation
{
    public Guid Id { get; set; }

    public int GoalId { get; set; }

    public Guid InvitedByUserId { get; set; }

    public Guid InvitedUserId { get; set; }

    public GoalParticipantRole Role { get; set; } = GoalParticipantRole.Reader;

    public GoalInvitationStatus Status { get; set; } = GoalInvitationStatus.Pending;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset? RespondedAt { get; set; }

    public Goal Goal { get; set; } = null!;

    public ApplicationUser InvitedByUser { get; set; } = null!;

    public ApplicationUser InvitedUser { get; set; } = null!;
}
