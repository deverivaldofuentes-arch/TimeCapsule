namespace TimeCapsule.Models.ViewModels.Account;

public sealed class AccountRecoveryConfirmationViewModel
{
    public Guid RequestId { get; set; }

    public string ContinuationCredential { get; set; } = string.Empty;
}
