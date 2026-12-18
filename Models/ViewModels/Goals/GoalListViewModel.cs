using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.ViewModels.Goals;

/// <summary>
/// Ámbito usado para filtrar objetivos personales, compartidos o de ambos tipos.
/// </summary>
public enum GoalScopeFilter
{
    All = 0,
    Personal = 1,
    Shared = 2
}

/// <summary>
/// Criterios de ordenamiento disponibles para la lista de objetivos.
/// </summary>
public enum GoalSortOption
{
    CreatedDesc = 0,
    CreatedAsc = 1,
    TargetDateAsc = 2,
    ProgressDesc = 3
}

/// <summary>
/// Filtros de búsqueda y paginación de la pantalla de objetivos.
/// </summary>
public class GoalListFilterViewModel
{
    public string? Search { get; set; }

    public GoalStatus? Status { get; set; }

    public GoalScopeFilter Scope { get; set; } = GoalScopeFilter.All;

    public GoalSortOption Sort { get; set; } = GoalSortOption.CreatedDesc;

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 9;
}

/// <summary>
/// Objetivo resumido en la lista, con progreso, pertenencia y permisos de gestión.
/// </summary>
public class GoalListItemViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? DescriptionSummary { get; set; }

    public GoalStatus Status { get; set; }

    public GoalProgressMode ProgressMode { get; set; }

    public int Progress { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly? TargetDate { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public bool IsShared { get; set; }

    public int? SharedJourneyId { get; set; }

    public string? SharedJourneyName { get; set; }

    public string OwnerDisplayName { get; set; } = string.Empty;

    public int MilestoneCount { get; set; }

    public int CompletedMilestoneCount { get; set; }

    public bool CanEdit { get; set; }

    public bool CanDelete { get; set; }
}

/// <summary>
/// Datos de la pantalla de objetivos: filtros, resultados, paginación e invitaciones pendientes.
/// </summary>
public class GoalListViewModel
{
    public GoalListFilterViewModel Filter { get; set; } = new();

    public IReadOnlyList<GoalListItemViewModel> Items { get; set; } = [];

    public int TotalCount { get; set; }

    public int TotalPages { get; set; }

    public bool HasPreviousPage => Filter.Page > 1;

    public bool HasNextPage => Filter.Page < TotalPages;

    public IReadOnlyList<GoalInvitationViewModel> PendingInvitations { get; set; } = [];
}
