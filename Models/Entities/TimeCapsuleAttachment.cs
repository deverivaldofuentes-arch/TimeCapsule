namespace TimeCapsule.Models.Entities;

/// <summary>
/// Archivo privado adjunto a una cápsula temporal cuya descarga depende del estado y permisos de la cápsula.
/// </summary>
public class TimeCapsuleAttachment
{
    public int Id { get; set; }

    public int TimeCapsuleId { get; set; }

    public string OriginalFileName { get; set; } = string.Empty;

    public string StoredFileName { get; set; } = string.Empty;

    public string StoragePath { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long FileSize { get; set; }

    public Guid UploadedByUserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public TimeCapsule TimeCapsule { get; set; } = null!;

    public ApplicationUser UploadedByUser { get; set; } = null!;
}
