namespace TimeCapsule.Models.Entities;

/// <summary>
/// Registro acotado de intentos públicos de recuperación para limitar fuerza bruta y solicitudes repetidas.
/// </summary>
public class AccountRecoveryAttempt
{
    public Guid Id { get; set; }

    public string IdentifierHash { get; set; } = string.Empty;

    public string IpHash { get; set; } = string.Empty;

    public DateTimeOffset AttemptedAt { get; set; }

    public string Outcome { get; set; } = string.Empty;
}
