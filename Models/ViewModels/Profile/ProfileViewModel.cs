using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace TimeCapsule.Models.ViewModels.Profile;

public sealed class ProfileViewModel
{
    [EmailAddress]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre visible es obligatorio.")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "El nombre visible no puede superar 100 caracteres.")]
    [Display(Name = "Nombre visible")]
    public string DisplayName { get; set; } = string.Empty;

    [StringLength(80, ErrorMessage = "El nombre no puede superar 80 caracteres.")]
    [Display(Name = "Nombre")]
    public string? FirstName { get; set; }

    [StringLength(80, ErrorMessage = "El apellido no puede superar 80 caracteres.")]
    [Display(Name = "Apellido")]
    public string? LastName { get; set; }

    [Required(ErrorMessage = "Selecciona una zona horaria.")]
    [Display(Name = "Zona horaria")]
    public string TimeZoneId { get; set; } = "UTC";

    public IReadOnlyList<SelectListItem> AvailableTimeZones { get; set; } = [];
}
