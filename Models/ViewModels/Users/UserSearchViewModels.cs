namespace TimeCapsule.Models.ViewModels.Users;

/// <summary>
/// Cuenta registrada devuelta por el autocompletado de correo electrónico.
/// </summary>
public sealed class RegisteredUserSearchItemViewModel
{
    public Guid Id { get; set; }

    public string Email { get; set; } = string.Empty;
}
