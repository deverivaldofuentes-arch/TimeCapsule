namespace TimeCapsule.Services.Email;

/// <summary>
/// Resultado del intento de despacho de correo electrónico.
/// </summary>
public sealed record EmailSendResult(bool Succeeded, bool ProviderConfigured, string? Message = null);

/// <summary>
/// Abstracción para el envío de correos transaccionales de cuenta (confirmación y recuperación).
/// </summary>
public interface IEmailSender
{
    bool IsConfigured { get; }

    Task<EmailSendResult> SendEmailAsync(
        string toEmail,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default);
}
