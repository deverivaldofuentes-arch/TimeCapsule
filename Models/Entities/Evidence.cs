namespace TimeCapsule.Models.Entities;

/// <summary>
/// Archivo de evidencia privado adjunto exclusivamente a una entrada de Journal o a un hito.
/// </summary>
public class Evidence
{
    public int Id { get; set; }

    public int? JournalEntryId { get; set; }

    public int? MilestoneId { get; set; }

    public string OriginalFileName { get; set; } = string.Empty;

    public string StoredFileName { get; set; } = string.Empty;

    public string StoragePath { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long FileSize { get; set; }

    public Guid UploadedByUserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public JournalEntry? JournalEntry { get; set; }

    public Milestone? Milestone { get; set; }

    public ApplicationUser UploadedByUser { get; set; } = null!;
}
