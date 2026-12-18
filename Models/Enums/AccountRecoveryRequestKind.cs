namespace TimeCapsule.Models.Enums;

/// <summary>
/// Tipo de operación solicitada en el flujo de recuperación de cuenta.
/// </summary>
public enum AccountRecoveryRequestKind
{
    PasswordRecovery = 1,
    RecoveryCodeRenewal = 2
}
