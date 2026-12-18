namespace TimeCapsule.Models.Enums;

/// <summary>
/// Estados del ciclo de vida de una invitación a un recorrido compartido.
/// </summary>
public enum InvitationStatus
{
    Pending = 1,
    Accepted = 2,
    Rejected = 3,
    Revoked = 4,
    Expired = 5
}
