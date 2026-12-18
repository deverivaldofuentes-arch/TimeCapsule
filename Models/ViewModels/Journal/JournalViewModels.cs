using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace TimeCapsule.Models.ViewModels.Journal;

public sealed class JournalIndexViewModel
{
    public string? Search { get; set; }

    public string? Tag { get; set; }

    public int Page { get; set; } = 1;

    public int TotalPages { get; set; } = 1;

    public int TotalCount { get; set; }

    public IReadOnlyList<JournalEntryListItemViewModel> Entries { get; set; } = [];
}

public sealed class JournalEntryListItemViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Summary { get; set; } = string.Empty;

    public DateTimeOffset EntryDateLocal { get; set; }

    public string AuthorDisplayName { get; set; } = string.Empty;

    public string? SharedJourneyName { get; set; }

    public IReadOnlyList<string> Tags { get; set; } = [];
}

public sealed class JournalEntryFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El título es obligatorio.")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "El título no puede superar 200 caracteres.")]
    [Display(Name = "Título")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "El contenido es obligatorio.")]
    [Display(Name = "Contenido")]
    public string Content { get; set; } = string.Empty;

    [Required(ErrorMessage = "La fecha del recuerdo es obligatoria.")]
    [Display(Name = "Fecha del recuerdo (tu zona horaria)")]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-ddTHH:mm}", ApplyFormatInEditMode = true)]
    public DateTime EntryDateLocal { get; set; }

    [Display(Name = "Compartir en un recorrido")]
    public bool IsShared { get; set; }

    [Display(Name = "Recorrido compartido")]
    public int? SharedJourneyId { get; set; }

    [Display(Name = "Objetivo asociado (opcional)")]
    public int? GoalId { get; set; }

    [Display(Name = "Libro de recuerdos (opcional)")]
    public int? MemoryBookId { get; set; }

    [StringLength(2000, ErrorMessage = "La lista de etiquetas es demasiado larga.")]
    [Display(Name = "Etiquetas (separadas por comas)")]
    public string? TagNames { get; set; }

    public long ExpectedUpdatedAtTicks { get; set; }

    public IReadOnlyList<SelectListItem> AvailableJourneys { get; set; } = [];

    public IReadOnlyList<SelectListItem> AvailableGoals { get; set; } = [];

    public IReadOnlyList<SelectListItem> AvailableMemoryBooks { get; set; } = [];
}

public sealed class JournalEntryDetailsViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public DateTimeOffset EntryDateLocal { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public string AuthorDisplayName { get; set; } = string.Empty;

    public bool IsShared { get; set; }

    public string? SharedJourneyName { get; set; }

    public int? GoalId { get; set; }

    public string? GoalTitle { get; set; }

    public bool CanEdit { get; set; }

    public bool CanDelete { get; set; }

    public IReadOnlyList<string> Tags { get; set; } = [];
}
