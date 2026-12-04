namespace TimeCapsule.Services.Email;

/// <summary>
/// Opciones de configuración para el proveedor de correo electrónico de TimeCapsule.
/// </summary>
public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public bool Enabled { get; set; }

    public string SmtpHost { get; set; } = string.Empty;

    public int SmtpPort { get; set; } = 587;

    public bool UseSsl { get; set; } = true;

    public string FromAddress { get; set; } = string.Empty;

    public string FromName { get; set; } = "TimeCapsule";

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
