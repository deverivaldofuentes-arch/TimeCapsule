namespace TimeCapsule.Models.Entities;

/// <summary>
/// Entrada del diario personal o vinculada a un recorrido compartido u objetivo.
/// </summary>
public class JournalEntry
{
    public int Id { get; set; }

    public Guid UserId { get; set; }

    public int? SharedJourneyId { get; set; }

    public int? GoalId { get; set; }

    public int? MemoryBookId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public DateTimeOffset EntryDate { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ApplicationUser User { get; set; } = null!;

    public SharedJourney? SharedJourney { get; set; }

    public Goal? Goal { get; set; }

    public MemoryBook? MemoryBook { get; set; }

    public ICollection<Evidence> Evidences { get; set; } = new List<Evidence>();

    public ICollection<JournalEntryTag> JournalEntryTags { get; set; } = new List<JournalEntryTag>();
}
