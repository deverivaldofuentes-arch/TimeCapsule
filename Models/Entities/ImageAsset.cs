using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.Entities;

/// <summary>
/// Imagen almacenada en la aplicación, con tipo, formato y dimensiones asociados.
/// </summary>
public class ImageAsset
{
    public Guid Id { get; set; }

    public Guid OwnerUserId { get; set; }

    public ImageAssetKind Kind { get; set; }

    public byte[] Content { get; set; } = [];

    public string MimeType { get; set; } = "image/webp";

    public string Extension { get; set; } = "webp";

    public long SizeBytes { get; set; }

    public int Width { get; set; }

    public int Height { get; set; }

    public DateTimeOffset UploadedAt { get; set; }

    public ApplicationUser OwnerUser { get; set; } = null!;
}
