namespace TimeCapsule.Models.Entities;

/// <summary>
/// Espacio o recorrido compartido para colaborar en objetivos, entradas y cápsulas.
/// </summary>
public class SharedJourney
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public Guid OwnerId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public bool IsArchived { get; set; }

    public ApplicationUser Owner { get; set; } = null!;

    public ICollection<SharedJourneyMember> Members { get; set; } = new List<SharedJourneyMember>();

    public ICollection<Goal> Goals { get; set; } = new List<Goal>();

    public ICollection<Invitation> Invitations { get; set; } = new List<Invitation>();

    public ICollection<JournalEntry> JournalEntries { get; set; } = new List<JournalEntry>();

    public ICollection<TimeCapsule> TimeCapsules { get; set; } = new List<TimeCapsule>();
}
