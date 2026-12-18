using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.ViewModels.Goals;

public class CreateGoalViewModel
{
    [Required(ErrorMessage = "El título del objetivo es obligatorio.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "El título debe tener entre 2 y 200 caracteres.")]
    [Display(Name = "Título")]
    public string Title { get; set; } = string.Empty;

    [StringLength(4000, ErrorMessage = "La descripción no puede superar los 4000 caracteres.")]
    [Display(Name = "Descripción")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "La fecha de inicio es obligatoria.")]
    [DataType(DataType.Date)]
    [Display(Name = "Fecha de inicio")]
    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    [DataType(DataType.Date)]
    [Display(Name = "Fecha objetivo (opcional)")]
    public DateOnly? TargetDate { get; set; }

    [Required(ErrorMessage = "Selecciona un modo de progreso.")]
    [Display(Name = "Modo de progreso")]
    public GoalProgressMode ProgressMode { get; set; } = GoalProgressMode.Manual;

    [Display(Name = "Tipo de objetivo")]
    public bool IsShared { get; set; }

    [Display(Name = "Recorrido compartido")]
    public int? SharedJourneyId { get; set; }

    public IReadOnlyList<SelectListItem> AvailableJourneys { get; set; } = [];

    [Display(Name = "Usuarios invitados")]
    public IReadOnlyList<Guid> InvitedUserIds { get; set; } = [];

    [Display(Name = "Rol de invitados")]
    public GoalParticipantRole InvitationRole { get; set; } = GoalParticipantRole.Reader;
}

public class EditGoalViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El título del objetivo es obligatorio.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "El título debe tener entre 2 y 200 caracteres.")]
    [Display(Name = "Título")]
    public string Title { get; set; } = string.Empty;

    [StringLength(4000, ErrorMessage = "La descripción no puede superar los 4000 caracteres.")]
    [Display(Name = "Descripción")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "La fecha de inicio es obligatoria.")]
    [DataType(DataType.Date)]
    [Display(Name = "Fecha de inicio")]
    public DateOnly StartDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Fecha objetivo (opcional)")]
    public DateOnly? TargetDate { get; set; }

    [Required(ErrorMessage = "Selecciona un estado válido.")]
    [Display(Name = "Estado")]
    public GoalStatus Status { get; set; }

    [Required(ErrorMessage = "Selecciona un modo de progreso.")]
    [Display(Name = "Modo de progreso")]
    public GoalProgressMode ProgressMode { get; set; }

    [Range(0, 100, ErrorMessage = "El progreso debe estar entre 0 y 100.")]
    [Display(Name = "Progreso (%)")]
    public int Progress { get; set; }

    /// <summary>
    /// Token de concurrencia optimista basado en UpdatedAt para detectar ediciones simultáneas.
    /// </summary>
    public long ExpectedUpdatedAtTicks { get; set; }

    // Solo informativos en la vista; nunca confiables en POST
    public bool IsShared { get; set; }

    public string? SharedJourneyName { get; set; }

    public IReadOnlyList<Guid> InvitedUserIds { get; set; } = [];
}

public class GoalProgressViewModel
{
    public int GoalId { get; set; }

    [Range(0, 100, ErrorMessage = "El progreso debe estar entre 0 y 100.")]
    [Display(Name = "Progreso (%)")]
    public int Progress { get; set; }

    public long ExpectedUpdatedAtTicks { get; set; }
}

public class GoalMilestoneSummaryViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateOnly? DueDate { get; set; }

    public MilestoneStatus Status { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public long UpdatedAtTicks { get; set; }
}

public class GoalDetailsViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public GoalStatus Status { get; set; }

    public GoalProgressMode ProgressMode { get; set; }

    public int Progress { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly? TargetDate { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public string OwnerDisplayName { get; set; } = string.Empty;

    public bool IsShared { get; set; }

    public int? SharedJourneyId { get; set; }

    public string? SharedJourneyName { get; set; }

    public SharedJourneyRole? CurrentUserJourneyRole { get; set; }

    public bool CanEdit { get; set; }

    public bool CanDelete { get; set; }

    public int MilestoneCount { get; set; }

    public int CompletedMilestoneCount { get; set; }

    public int JournalEntryCount { get; set; }

    public int TimeCapsuleCount { get; set; }

    public IReadOnlyList<GoalMilestoneSummaryViewModel> Milestones { get; set; } = [];

    public IReadOnlyList<GoalParticipantViewModel> Participants { get; set; } = [];

    public IReadOnlyList<GoalInvitationViewModel> Invitations { get; set; } = [];
}

public class DeleteGoalViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public GoalStatus Status { get; set; }

    public GoalProgressMode ProgressMode { get; set; }

    public int Progress { get; set; }

    public bool IsShared { get; set; }

    public string? SharedJourneyName { get; set; }

    public int MilestoneCount { get; set; }

    public int JournalEntryCount { get; set; }

    public int TimeCapsuleCount { get; set; }

    public bool HasDependencies => MilestoneCount > 0 || JournalEntryCount > 0 || TimeCapsuleCount > 0;
}
