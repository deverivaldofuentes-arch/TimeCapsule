namespace TimeCapsule.Models.ViewModels.Profile;

public sealed class PublicProfileViewModel
{
    public string PublicSlug { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string? PublicBio { get; set; }

    public Guid? ProfilePhotoImageId { get; set; }

    public Guid? ProfileCoverImageId { get; set; }

    public DateTimeOffset JoinedAt { get; set; }
}
