using System.ComponentModel.DataAnnotations;

namespace TimeCapsule.Models.ViewModels.Profile;

/// <summary>
/// Formulario de actualización telefónica; exige número internacional con formato + y 8 a 15 dígitos, más la contraseña actual.
/// </summary>
public sealed class PhoneNumberUpdateViewModel
{
    [Required(ErrorMessage = "Ingresa un teléfono internacional.")]
    [RegularExpression(@"^\+[1-9]\d{7,14}$", ErrorMessage = "Ingresa un teléfono internacional válido en formato + seguido de 8 a 15 dígitos.")]
    [Display(Name = "Teléfono internacional")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma tu contraseña actual.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña actual")]
    public string CurrentPassword { get; set; } = string.Empty;
}
