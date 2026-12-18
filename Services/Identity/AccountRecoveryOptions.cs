namespace TimeCapsule.Services.Identity;

/// <summary>
/// Contiene las opciones configurables de tiempos de vida y caducidad usadas por el flujo de recuperación de cuenta.
/// </summary>
public sealed class AccountRecoveryOptions
{
    public const string SectionName = "AccountRecovery";

    public int ContinuationLifetimeMinutes { get; set; } = 60;

    public int VerificationCodeLifetimeMinutes { get; set; } = 10;

    public int VerificationCodeResendCooldownSeconds { get; set; } = 60;

    public int PasswordResetAuthorizationLifetimeMinutes { get; set; } = 15;
}
