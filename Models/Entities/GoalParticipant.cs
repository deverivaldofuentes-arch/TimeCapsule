using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.Entities;

/// <summary>
/// Usuario miembro de un objetivo y rol que posee dentro de este.
/// </summary>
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
