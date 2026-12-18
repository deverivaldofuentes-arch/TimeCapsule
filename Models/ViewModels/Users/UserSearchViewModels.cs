namespace TimeCapsule.Models.ViewModels.Users;

/// <summary>
/// Resultado de búsqueda de una cuenta registrada, con identificador público e imagen opcional.
/// </summary>
public sealed class RegisteredUserSearchItemViewModel
{
    public Guid Id { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string PublicIdentifier { get; set; } = string.Empty;

    public string? ProfileImagePath { get; set; }
}
