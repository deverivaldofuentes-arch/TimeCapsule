namespace TimeCapsule.Models.Enums;

/// <summary>
/// Estados del ciclo de vida de una invitación a un objetivo.
/// </summary>
public enum GoalInvitationStatus
{
    Pending = 1,
    Accepted = 2,
    Rejected = 3,
    Revoked = 4,
    Expired = 5
}
