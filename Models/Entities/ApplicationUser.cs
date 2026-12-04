using Microsoft.AspNetCore.Identity;

namespace TimeCapsule.Models.Entities;

/// <summary>
/// Usuario registrado en TimeCapsule que extiende ASP.NET Core Identity con identificador Guid.
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = string.Empty;

    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public string? ProfileImagePath { get; set; }

    public string TimeZoneId { get; set; } = "UTC";

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<SharedJourney> OwnedSharedJourneys { get; set; } = new List<SharedJourney>();

    public ICollection<SharedJourneyMember> SharedJourneyMemberships { get; set; } = new List<SharedJourneyMember>();

    public ICollection<Goal> OwnedGoals { get; set; } = new List<Goal>();

    public ICollection<JournalEntry> JournalEntries { get; set; } = new List<JournalEntry>();

    public ICollection<TimeCapsule> TimeCapsules { get; set; } = new List<TimeCapsule>();

    public ICollection<Evidence> UploadedEvidences { get; set; } = new List<Evidence>();

    public ICollection<TimeCapsuleAttachment> UploadedTimeCapsuleAttachments { get; set; } = new List<TimeCapsuleAttachment>();

    public ICollection<Invitation> SentInvitations { get; set; } = new List<Invitation>();

    public ICollection<Invitation> ReceivedInvitations { get; set; } = new List<Invitation>();

    public ICollection<Tag> Tags { get; set; } = new List<Tag>();
}
