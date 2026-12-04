using System.ComponentModel.DataAnnotations;

namespace TimeCapsule.Models.ViewModels.Account;

public class ResetPasswordViewModel
{
    [Required(ErrorMessage = "Ingresa el correo electrónico de tu cuenta.")]
    [EmailAddress(ErrorMessage = "Ingresa un correo electrónico válido.")]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "El enlace de restablecimiento no es válido.")]
    public string Token { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa tu nueva contraseña.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La nueva contraseña debe tener al menos 8 caracteres.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contraseña")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma tu nueva contraseña.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Las contraseñas no coinciden.")]
    [Display(Name = "Confirmar nueva contraseña")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
