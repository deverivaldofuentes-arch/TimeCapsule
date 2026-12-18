namespace TimeCapsule.Models.ViewModels.Profile;

/// <summary>
/// Datos públicos de perfil que se muestran en la página de una persona usuaria.
/// </summary>
public sealed class PublicProfileViewModel
{
    public string PublicSlug { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string? PublicBio { get; set; }

    public Guid? ProfilePhotoImageId { get; set; }

    public Guid? ProfileCoverImageId { get; set; }

    public DateTimeOffset JoinedAt { get; set; }
}
