namespace TimeCapsule.Models.Enums;

/// <summary>
/// Estados posibles de una solicitud de recuperación de cuenta.
/// </summary>
public enum AccountRecoveryStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Expired = 4,
    Used = 5,
    Cancelled = 6,
    ManualReview = 7
}
