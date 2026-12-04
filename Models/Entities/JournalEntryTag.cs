namespace TimeCapsule.Models.Entities;

/// <summary>
/// Entidad de unión muchos a muchos entre JournalEntry y Tag.
/// </summary>
public class JournalEntryTag
{
    public int JournalEntryId { get; set; }

    public int TagId { get; set; }

    public JournalEntry JournalEntry { get; set; } = null!;

    public Tag Tag { get; set; } = null!;
}
