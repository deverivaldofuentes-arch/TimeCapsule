using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.ViewModels.Goals;

public sealed class CreateGoalInvitationsViewModel
{
    public IReadOnlyList<Guid> UserIds { get; set; } = [];

    public GoalParticipantRole Role { get; set; } = GoalParticipantRole.Reader;
}

public sealed class GoalInvitationViewModel
{
    public Guid Id { get; set; }

    public int GoalId { get; set; }

    public string GoalTitle { get; set; } = string.Empty;

    public string InvitedByName { get; set; } = string.Empty;

    public string InvitedUserName { get; set; } = string.Empty;

    public GoalParticipantRole Role { get; set; }

    public GoalInvitationStatus Status { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset? RespondedAt { get; set; }
}

public sealed class GoalParticipantViewModel
{
    public Guid UserId { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public GoalParticipantRole Role { get; set; }

    public DateTimeOffset JoinedAt { get; set; }
}
