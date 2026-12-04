namespace TimeCapsule.Services.Identity;

/// <summary>
/// Política de confirmación de cuenta y URL pública base para ASP.NET Core Identity.
/// </summary>
public sealed class IdentityPolicyOptions
{
    public const string SectionName = "IdentityPolicy";

    /// <summary>
    /// Cuando es true exige confirmación por correo antes de permitir el inicio de sesión.
    /// Permanece en false hasta configurar un proveedor SMTP/transaccional operativo.
    /// </summary>
    public bool RequireConfirmedAccount { get; set; }

    /// <summary>
    /// URL pública explícita (p. ej. https://timecapsule.example.com) usada para construir enlaces de confirmación y recuperación sin confiar en la cabecera Host.
    /// </summary>
    public string PublicBaseUrl { get; set; } = string.Empty;
}
