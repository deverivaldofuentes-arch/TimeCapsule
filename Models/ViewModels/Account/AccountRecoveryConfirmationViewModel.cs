namespace TimeCapsule.Models.ViewModels.Account;

/// <summary>
/// Datos para continuar desde la confirmación de una solicitud de recuperación.
/// </summary>
public sealed class AccountRecoveryConfirmationViewModel
{
    public Guid RequestId { get; set; }

    public string ContinuationCredential { get; set; } = string.Empty;
}
