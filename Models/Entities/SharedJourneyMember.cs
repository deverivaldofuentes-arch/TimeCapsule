using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.Entities;

/// <summary>
/// Participación y rol de un usuario dentro de un recorrido compartido.
/// </summary>
public class SharedJourneyMember
{
    public int Id { get; set; }

    public int SharedJourneyId { get; set; }

    public Guid UserId { get; set; }

    public SharedJourneyRole Role { get; set; }

    public DateTimeOffset JoinedAt { get; set; }

    public SharedJourney SharedJourney { get; set; } = null!;

    public ApplicationUser User { get; set; } = null!;
}
