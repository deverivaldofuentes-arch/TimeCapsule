namespace TimeCapsule.Models.ViewModels.Account;

/// <summary>
/// Modelo de la pantalla que presenta los códigos de recuperación emitidos y el destino opcional al continuar.
/// </summary>
public sealed class RecoveryCodesViewModel
{
    public IReadOnlyList<string> Codes { get; set; } = [];

    public string? ReturnUrl { get; set; }
}
