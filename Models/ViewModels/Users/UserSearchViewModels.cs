namespace TimeCapsule.Models.ViewModels.Users;

public sealed class RegisteredUserSearchItemViewModel
{
    public Guid Id { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string PublicIdentifier { get; set; } = string.Empty;

    public string? ProfileImagePath { get; set; }
}
