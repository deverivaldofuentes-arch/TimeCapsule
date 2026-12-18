namespace TimeCapsule.Models.ViewModels.Account;

public sealed class RecoveryCodesViewModel
{
    public IReadOnlyList<string> Codes { get; set; } = [];

    public string? ReturnUrl { get; set; }
}
