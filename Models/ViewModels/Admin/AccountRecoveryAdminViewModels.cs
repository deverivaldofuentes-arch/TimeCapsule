using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.ViewModels.Admin;

public sealed class AccountRecoveryAdminListViewModel
{
    public IReadOnlyList<AccountRecoveryAdminListItemViewModel> Pending { get; set; } =
        [];

    public IReadOnlyList<AccountRecoveryAdminListItemViewModel> History { get; set; } =
        [];
}

public sealed class AccountRecoveryAdminListItemViewModel
{
    public Guid Id { get; set; }
    public string AccountLabel { get; set; } = string.Empty;
    public string MaskedPhone { get; set; } = "Sin teléfono verificado";
    public AccountRecoveryStatus Status { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string? AssignedAdminName { get; set; }
    public string? ReviewedByName { get; set; }
}

public sealed class AccountRecoveryAdminDetailsViewModel
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string MaskedPhone { get; set; } = "No registrado";
    public bool PhoneNumberConfirmed { get; set; }
    public bool EmailConfirmed { get; set; }
    public DateTimeOffset? AccountCreatedAt { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }
    public AccountRecoveryStatus Status { get; set; }
    public string RecoveryCodeState { get; set; } = "No disponible";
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

public sealed class AccountRecoveryAdminAuditViewModel
{
    public Guid Id { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Outcome { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
    public string? Details { get; set; }
    public string? ActorName { get; set; }
}
