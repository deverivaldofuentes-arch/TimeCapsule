using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.ViewModels.Goals;

/// <summary>
/// Datos para invitar usuarios a un objetivo y asignarles un rol de participación.
/// </summary>
public sealed class CreateGoalInvitationsViewModel
{
    public IReadOnlyList<Guid> UserIds { get; set; } = [];

    public GoalParticipantRole Role { get; set; } = GoalParticipantRole.Reader;
}

/// <summary>
/// Invitación a un objetivo presentada con sus participantes, estado y fechas.
/// </summary>
public sealed class GoalInvitationViewModel
{
    public Guid Id { get; set; }

    public int GoalId { get; set; }

    public string GoalTitle { get; set; } = string.Empty;

    public string? GoalDescription { get; set; }

    public string InvitedByName { get; set; } = string.Empty;

    public string InvitedByUserName { get; set; } = string.Empty;

    public string InvitedByEmail { get; set; } = string.Empty;

    public string InvitedUserName { get; set; } = string.Empty;

    public string InvitedUserEmail { get; set; } = string.Empty;

    public GoalParticipantRole Role { get; set; }

    public GoalInvitationStatus Status { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset? RespondedAt { get; set; }
}

/// <summary>
/// Participante mostrado en el detalle de un objetivo, con su rol y fecha de incorporación.
/// </summary>
public sealed class GoalParticipantViewModel
{
    public Guid UserId { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public GoalParticipantRole Role { get; set; }

    public DateTimeOffset JoinedAt { get; set; }
}
