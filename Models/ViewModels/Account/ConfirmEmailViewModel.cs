namespace TimeCapsule.Models.ViewModels.Account;

public class ConfirmEmailViewModel
{
    public bool Succeeded { get; set; }

    public bool PendingConfirmationNotice { get; set; }

    public bool EmailProviderConfigured { get; set; }

    public string Title { get; set; } = string.Empty;

    public string StatusMessage { get; set; } = string.Empty;
}
