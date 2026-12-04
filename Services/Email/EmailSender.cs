using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace TimeCapsule.Services.Email;

/// <summary>
/// Implementación SMTP de IEmailSender que nunca simula envíos ni expone tokens en logs cuando no hay proveedor configurado.
/// </summary>
public sealed class EmailSender : IEmailSender
{
    private readonly EmailOptions _options;
    private readonly ILogger<EmailSender> _logger;

    public EmailSender(IOptions<EmailOptions> options, ILogger<EmailSender> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public bool IsConfigured =>
        _options.Enabled &&
        !string.IsNullOrWhiteSpace(_options.SmtpHost) &&
        !string.IsNullOrWhiteSpace(_options.FromAddress);

    public async Task<EmailSendResult> SendEmailAsync(
        string toEmail,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            _logger.LogWarning(
                "No existe un proveedor de correo operativo configurado. No se envió el correo '{Subject}' y no se registró contenido sensible.",
                subject);

            return new EmailSendResult(
                Succeeded: false,
                ProviderConfigured: false,
                Message: "No hay un proveedor de correo configurado en el entorno actual.");
        }

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(_options.FromAddress, _options.FromName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(toEmail);

            using var client = new SmtpClient(_options.SmtpHost, _options.SmtpPort)
            {
                EnableSsl = _options.UseSsl
            };

            if (!string.IsNullOrWhiteSpace(_options.Username))
            {
                client.Credentials = new NetworkCredential(_options.Username, _options.Password);
            }

            cancellationToken.ThrowIfCancellationRequested();
            await client.SendMailAsync(message, cancellationToken);

            _logger.LogInformation("Correo transaccional '{Subject}' enviado correctamente.", subject);
            return new EmailSendResult(Succeeded: true, ProviderConfigured: true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(
                ex,
                "Error al intentar enviar el correo transaccional '{Subject}' mediante el proveedor SMTP configurado.",
                subject);

            return new EmailSendResult(
                Succeeded: false,
                ProviderConfigured: true,
                Message: "No se pudo completar el envío del correo electrónico.");
        }
    }
}
