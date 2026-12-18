namespace TimeCapsule.Models.Entities;

/// <summary>
/// Libro de recuerdos de un usuario que agrupa entradas y puede tener portada.
/// </summary>
public class MemoryBook
{
    public int Id { get; set; }

    public Guid OwnerId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public Guid? CoverImageId { get; set; }

    public Models.Enums.MemoryBookStatus Status { get; set; } =
        Models.Enums.MemoryBookStatus.Active;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ApplicationUser Owner { get; set; } = null!;

    public ImageAsset? CoverImage { get; set; }

    public ICollection<JournalEntry> Entries { get; set; } = new List<JournalEntry>();
}
