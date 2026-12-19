using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.ViewModels.Dashboard;

/// <summary>
/// Datos agregados de la pantalla principal: metas, próximos hitos, entradas recientes y cápsulas.
/// </summary>
public sealed class DashboardViewModel
{
    public string DisplayName { get; set; } = string.Empty;

    public int ActiveGoalCount { get; set; }

    public int UpcomingMilestoneCount { get; set; }

    public IReadOnlyList<DashboardGoalViewModel> Goals { get; set; } = [];

    public IReadOnlyList<DashboardMilestoneViewModel> UpcomingMilestones { get; set; } = [];

    public IReadOnlyList<DashboardJournalEntryViewModel> RecentEntries { get; set; } = [];

    public IReadOnlyList<DashboardCapsuleViewModel> Capsules { get; set; } = [];
}

/// <summary>
/// Resumen de un objetivo y su progreso para el panel principal.
/// </summary>
public sealed class DashboardGoalViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public int Progress { get; set; }

    public GoalStatus Status { get; set; }

    public string? SharedJourneyName { get; set; }

    public IReadOnlyList<string> CollaboratorNames { get; set; } = [];
}

/// <summary>
/// Hito próximo junto con el objetivo al que pertenece.
/// </summary>
public sealed class DashboardMilestoneViewModel
{
    public int Id { get; set; }

    public int GoalId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string GoalTitle { get; set; } = string.Empty;

    public DateOnly DueDate { get; set; }
}

/// <summary>
/// Entrada reciente del diario presentada en el panel principal.
/// </summary>
public sealed class DashboardJournalEntryViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public DateTimeOffset EntryDateLocal { get; set; }
}

/// <summary>
/// Resumen de una cápsula temporal y su fecha de apertura para el panel principal.
/// </summary>
public sealed class DashboardCapsuleViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public DateTimeOffset OpeningDateLocal { get; set; }

    public TimeCapsuleStatus Status { get; set; }
}
