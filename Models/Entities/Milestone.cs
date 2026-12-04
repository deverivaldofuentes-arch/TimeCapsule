using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.Entities;

/// <summary>
/// Hito específico perteneciente a un objetivo.
/// </summary>
public class Milestone
{
    public int Id { get; set; }

    public int GoalId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateOnly? DueDate { get; set; }

    public MilestoneStatus Status { get; set; } = MilestoneStatus.Pending;

    public DateTimeOffset? CompletedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public Goal Goal { get; set; } = null!;

    public ICollection<Evidence> Evidences { get; set; } = new List<Evidence>();
}
