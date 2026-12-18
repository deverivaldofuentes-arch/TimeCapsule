using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.ViewModels.Admin;

/// <summary>
/// Filtros y resultados pendientes e históricos de la pantalla administrativa de solicitudes de recuperación.
/// </summary>
public sealed class AccountRecoveryAdminListViewModel
{
    public string? Search { get; set; }
    public AccountRecoveryStatus? StatusFilter { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }

    public IReadOnlyList<AccountRecoveryAdminListItemViewModel> Pending { get; set; } =
        [];

    public IReadOnlyList<AccountRecoveryAdminListItemViewModel> History { get; set; } =
        [];
}

/// <summary>
/// Resumen de una solicitud de recuperación mostrado en las listas de administración.
/// </summary>
public sealed class AccountRecoveryAdminListItemViewModel
{
    public Guid Id { get; set; }
    public string AccountLabel { get; set; } = string.Empty;
    public string MaskedPhone { get; set; } = "Sin teléfono verificado";
    public AccountRecoveryRequestKind RequestKind { get; set; }
    public AccountRecoveryStatus Status { get; set; }
    public string RecoveryCodeState { get; set; } = "No disponible";
    public bool PhoneNumberConfirmed { get; set; }
    public string PhoneProofState { get; set; } = "No generado";
    public DateTimeOffset RequestedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string? AssignedAdminName { get; set; }
    public string? ReviewedByName { get; set; }
}

/// <summary>
/// Detalle administrativo de una solicitud, su verificación telefónica, permisos de acción y eventos de auditoría.
/// </summary>
public sealed class AccountRecoveryAdminDetailsViewModel
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string MaskedPhone { get; set; } = "No registrado";
    public string? VerifiedPhoneNumber { get; set; }
    public bool PhoneNumberConfirmed { get; set; }
    public bool EmailConfirmed { get; set; }
    public DateTimeOffset? AccountCreatedAt { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }
    public AccountRecoveryStatus Status { get; set; }
    public AccountRecoveryRequestKind RequestKind { get; set; }
    public string RecoveryCodeState { get; set; } = "No disponible";
    public string PhoneProofState { get; set; } = "No generado";
    public DateTimeOffset? PhoneProofVerifiedAt { get; set; }
    public DateTimeOffset? PasswordResetAuthorizationExpiresAt { get; set; }
    public WhatsAppDeliveryStatus WhatsAppDeliveryStatus { get; set; }
    public DateTimeOffset? WhatsAppSentAt { get; set; }
    public Guid? ActiveChallengeId { get; set; }
    public bool ActiveChallengeDelivered { get; set; }
    public DateTimeOffset? ActiveChallengeCreatedAt { get; set; }
    public DateTimeOffset? ActiveChallengeExpiresAt { get; set; }
    public DateTimeOffset? PhoneProofResendAvailableAt { get; set; }
    public bool CanApprove { get; set; }
    public bool CanReject { get; set; }
    public bool CanManualReview { get; set; }
    public bool CanIssuePhoneProof { get; set; }
    public bool CurrentAdminIsAssignedAdmin { get; set; }
    public string? AssignedAdminName { get; set; }
    public string? ReviewedByName { get; set; }
    public int ActiveChallengeFailedAttempts { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public DateTimeOffset? RejectedAt { get; set; }
    public DateTimeOffset? TokenExpiresAt { get; set; }
    public string? ReviewJustification { get; set; }
    public string? RejectionReason { get; set; }
    public IReadOnlyList<AccountRecoveryAdminAuditViewModel> AuditEvents { get; set; } =
        [];
}

/// <summary>
/// Vista temporal del secreto de recuperación entregado a la persona titular y del teléfono verificado.
/// </summary>
public sealed class AdminOneTimeSecretViewModel
{
    public Guid RequestId { get; set; }
    public string RecipientName { get; set; } = string.Empty;
    public string VerifiedPhoneNumber { get; set; } = string.Empty;
    public IReadOnlyList<string> RecoveryCodes { get; set; } = [];
}

/// <summary>
/// Datos de la pantalla administrativa que muestra el código temporal de prueba telefónica y su vencimiento.
/// </summary>
public sealed class AdminPhoneProofCodeViewModel
{
    public Guid RequestId { get; set; }
    public Guid ChallengeId { get; set; }
    public string RecipientName { get; set; } = string.Empty;
    public string RecipientPhoneNumber { get; set; } = string.Empty;
    public string VerificationCode { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
}

/// <summary>
/// Evento de auditoría presentado en el detalle administrativo de recuperación.
/// </summary>
public sealed class AccountRecoveryAdminAuditViewModel
{
    public Guid Id { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Outcome { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
    public string? Details { get; set; }
    public string? ActorName { get; set; }
}
