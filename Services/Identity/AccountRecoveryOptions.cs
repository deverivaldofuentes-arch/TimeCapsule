namespace TimeCapsule.Services.Identity;

public sealed class AccountRecoveryOptions
{
    public const string SectionName = "AccountRecovery";

    public int ContinuationLifetimeMinutes { get; set; } = 60;
}
