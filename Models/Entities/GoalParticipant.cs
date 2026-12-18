using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.Entities;

public class GoalParticipant
{
    public int Id { get; set; }

    public int GoalId { get; set; }

    public Guid UserId { get; set; }

    public GoalParticipantRole Role { get; set; } = GoalParticipantRole.Reader;

    public DateTimeOffset JoinedAt { get; set; }

    public Goal Goal { get; set; } = null!;

    public ApplicationUser User { get; set; } = null!;
}
