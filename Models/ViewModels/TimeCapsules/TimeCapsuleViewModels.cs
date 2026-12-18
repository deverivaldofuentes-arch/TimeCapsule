using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.ViewModels.TimeCapsules;

/// <summary>
/// Colección de cápsulas temporales mostrada en la pantalla de listado.
/// </summary>
public sealed class TimeCapsuleIndexViewModel
{
    public IReadOnlyList<TimeCapsuleListItemViewModel> Capsules { get; set; } = [];
}

/// <summary>
/// Resumen de una cápsula temporal para el listado, con fechas locales y estado.
/// </summary>
public sealed class TimeCapsuleListItemViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtLocal { get; set; }

    public DateTimeOffset OpeningDateLocal { get; set; }

    public TimeCapsuleStatus Status { get; set; }
}

/// <summary>
/// Formulario de creación de una cápsula; exige título, mensaje y fecha de apertura.
/// </summary>
public sealed class TimeCapsuleFormViewModel
{
    [Required(ErrorMessage = "El título es obligatorio.")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "El título no puede superar 200 caracteres.")]
    [Display(Name = "Título")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "El mensaje es obligatorio.")]
    [Display(Name = "Mensaje protegido")]
    public string Content { get; set; } = string.Empty;

    [Required(ErrorMessage = "La fecha de apertura es obligatoria.")]
    [Display(Name = "Abrir después de (tu zona horaria)")]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-ddTHH:mm}", ApplyFormatInEditMode = true)]
    public DateTime OpeningDateLocal { get; set; }

    [Display(Name = "Objetivo personal asociado (opcional)")]
    public int? GoalId { get; set; }

    public IReadOnlyList<SelectListItem> AvailableGoals { get; set; } = [];
}

/// <summary>
/// Datos de detalle de una cápsula, incluido su contenido cuando está disponible y si puede abrirse.
/// </summary>
public sealed class TimeCapsuleDetailsViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtLocal { get; set; }

    public DateTimeOffset OpeningDateLocal { get; set; }

    public DateTimeOffset? OpenedAtLocal { get; set; }

    public TimeCapsuleStatus Status { get; set; }

    public string? Content { get; set; }

    public bool CanOpen { get; set; }

    public string? GoalTitle { get; set; }
}
