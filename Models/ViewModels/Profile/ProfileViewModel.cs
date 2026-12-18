using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace TimeCapsule.Models.ViewModels.Profile;

/// <summary>
/// Formulario de perfil para editar datos personales, zona horaria, presentación pública e imágenes; aplica límites de longitud y campos obligatorios.
/// </summary>
public sealed class ProfileViewModel
{
    [EmailAddress]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;

    public string? PhoneNumber { get; set; }

    public bool PhoneNumberConfirmed { get; set; }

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

    [StringLength(60, ErrorMessage = "El identificador público no puede superar 60 caracteres.")]
    [Display(Name = "Nombre de usuario público")]
    public string? PublicSlug { get; set; }

    [StringLength(280, ErrorMessage = "La descripción pública no puede superar 280 caracteres.")]
    [Display(Name = "Descripción pública")]
    public string? PublicBio { get; set; }

    [Display(Name = "Perfil público")]
    public bool PublicProfileEnabled { get; set; }

    public Guid? ProfilePhotoImageId { get; set; }

    public Guid? ProfileCoverImageId { get; set; }
}
