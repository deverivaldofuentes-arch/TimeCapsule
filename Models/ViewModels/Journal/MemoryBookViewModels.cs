using System.ComponentModel.DataAnnotations;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.ViewModels.Journal;

/// <summary>
/// Formulario de creación o edición de un libro de recuerdos; exige un título de 2 a 150 caracteres y limita la descripción a 2000.
/// </summary>
public sealed class MemoryBookFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El título es obligatorio.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "El título debe tener entre 2 y 150 caracteres.")]
    [Display(Name = "Título")]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "La descripción no puede superar 2000 caracteres.")]
    [Display(Name = "Descripción")]
    public string? Description { get; set; }

    [Display(Name = "Estado")]
    public MemoryBookStatus Status { get; set; } = MemoryBookStatus.Active;

    public Guid? CoverImageId { get; set; }
}

/// <summary>
/// Libro resumido para la lista, con portada, estado, cantidad de entradas y fecha de actualización.
/// </summary>
public sealed class MemoryBookListItemViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public Guid? CoverImageId { get; set; }

    public MemoryBookStatus Status { get; set; }

    public int EntryCount { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
