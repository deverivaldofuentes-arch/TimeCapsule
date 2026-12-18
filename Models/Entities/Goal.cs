using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.Entities;

/// <summary>
/// Objetivo personal o vinculado a un recorrido compartido.
/// </summary>
public class Goal
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public Guid OwnerId { get; set; }

    public int? SharedJourneyId { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly? TargetDate { get; set; }

    public GoalStatus Status { get; set; } = GoalStatus.Active;

    public GoalProgressMode ProgressMode { get; set; } = GoalProgressMode.Manual;

    public int Progress { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public ApplicationUser Owner { get; set; } = null!;

    public SharedJourney? SharedJourney { get; set; }

    public ICollection<Milestone> Milestones { get; set; } = new List<Milestone>();

    public ICollection<JournalEntry> JournalEntries { get; set; } = new List<JournalEntry>();

    public ICollection<TimeCapsule> TimeCapsules { get; set; } = new List<TimeCapsule>();

    public ICollection<GoalParticipant> Participants { get; set; } = new List<GoalParticipant>();

    public ICollection<GoalInvitation> Invitations { get; set; } = new List<GoalInvitation>();
}
