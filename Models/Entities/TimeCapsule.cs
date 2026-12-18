using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.Entities;

/// <summary>
/// Cápsula temporal que protege un mensaje o recuerdo hasta su fecha autorizada de apertura en UTC.
/// </summary>
public class TimeCapsule
{
    public int Id { get; set; }

    public Guid UserId { get; set; }

    public int? SharedJourneyId { get; set; }

    public int? GoalId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset OpeningDate { get; set; }

    public TimeCapsuleStatus Status { get; set; } = TimeCapsuleStatus.Sealed;

    public DateTimeOffset? OpenedAt { get; set; }

    public ApplicationUser User { get; set; } = null!;

    public SharedJourney? SharedJourney { get; set; }

    public Goal? Goal { get; set; }

    public ICollection<TimeCapsuleAttachment> Attachments { get; set; } = new List<TimeCapsuleAttachment>();
}
