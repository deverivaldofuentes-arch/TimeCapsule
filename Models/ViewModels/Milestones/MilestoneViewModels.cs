using System.ComponentModel.DataAnnotations;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.ViewModels.Milestones;

/// <summary>
/// Datos de la lista de hitos de un objetivo, incluido su progreso y permisos de gestión.
/// </summary>
public class MilestoneListViewModel
{
    public int GoalId { get; set; }

    public string GoalTitle { get; set; } = string.Empty;

    public GoalProgressMode GoalProgressMode { get; set; }

    public int GoalProgress { get; set; }

    public int TotalCount { get; set; }

    public int CompletedCount { get; set; }

    public bool CanManage { get; set; }

    public bool CanDelete { get; set; }

    public IReadOnlyList<MilestoneListItemViewModel> Items { get; set; } = [];
}

/// <summary>
/// Hito resumido para mostrarlo en la lista de un objetivo.
/// </summary>
public class MilestoneListItemViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateOnly? DueDate { get; set; }

    public MilestoneStatus Status { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public long UpdatedAtTicks { get; set; }
}

/// <summary>
/// Formulario de creación de un hito; valida título de 2 a 200 caracteres y descripción de hasta 2000.
/// </summary>
public class CreateMilestoneViewModel
{
    [Required]
    public int GoalId { get; set; }

    [Required(ErrorMessage = "El título del hito es obligatorio.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "El título debe tener entre 2 y 200 caracteres.")]
    [Display(Name = "Título del hito")]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "La descripción no puede superar los 2000 caracteres.")]
    [Display(Name = "Descripción (opcional)")]
    public string? Description { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Fecha límite (opcional)")]
    public DateOnly? DueDate { get; set; }

    // Informativo para la vista
    public string GoalTitle { get; set; } = string.Empty;

    public DateOnly GoalStartDate { get; set; }

    public GoalProgressMode GoalProgressMode { get; set; }
}

/// <summary>
/// Formulario de edición de un hito; valida título de 2 a 200 caracteres y descripción de hasta 2000.
/// </summary>
public class EditMilestoneViewModel
{
    public int Id { get; set; }

    public int GoalId { get; set; }

    [Required(ErrorMessage = "El título del hito es obligatorio.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "El título debe tener entre 2 y 200 caracteres.")]
    [Display(Name = "Título del hito")]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "La descripción no puede superar los 2000 caracteres.")]
    [Display(Name = "Descripción (opcional)")]
    public string? Description { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Fecha límite (opcional)")]
    public DateOnly? DueDate { get; set; }

    /// <summary>
    /// Marca temporal esperada que permite detectar cambios concurrentes al editar el hito.
    /// </summary>
    public long ExpectedUpdatedAtTicks { get; set; }

    // Informativos para la vista
    public MilestoneStatus Status { get; set; }

    public string GoalTitle { get; set; } = string.Empty;

    public DateOnly GoalStartDate { get; set; }

    public GoalProgressMode GoalProgressMode { get; set; }
}

/// <summary>
/// Datos de detalle de un hito, su objetivo, evidencias y permisos de edición.
/// </summary>
public class MilestoneDetailsViewModel
{
    public int Id { get; set; }

    public int GoalId { get; set; }

    public string GoalTitle { get; set; } = string.Empty;

    public GoalProgressMode GoalProgressMode { get; set; }

    public int GoalProgress { get; set; }

    public bool GoalIsShared { get; set; }

    public string? SharedJourneyName { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public MilestoneStatus Status { get; set; }

    public DateOnly? DueDate { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public bool CanEdit { get; set; }

    public bool CanDelete { get; set; }

    public int EvidenceCount { get; set; }
}

/// <summary>
/// Datos de confirmación de eliminación de un hito y de sus evidencias asociadas.
/// </summary>
public class DeleteMilestoneViewModel
{
    public int Id { get; set; }

    public int GoalId { get; set; }

    public string GoalTitle { get; set; } = string.Empty;

    public GoalProgressMode GoalProgressMode { get; set; }

    public string Title { get; set; } = string.Empty;

    public MilestoneStatus Status { get; set; }

    public int EvidenceCount { get; set; }

    /// <summary>
    /// Marca temporal esperada que permite detectar cambios concurrentes antes de eliminar el hito.
    /// </summary>
    public long ExpectedUpdatedAtTicks { get; set; }

    public bool HasDependencies => EvidenceCount > 0;
}
