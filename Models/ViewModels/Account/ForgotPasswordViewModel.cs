using System.ComponentModel.DataAnnotations;

namespace TimeCapsule.Models.ViewModels.Account;

public class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "Ingresa el correo electrónico de tu cuenta.")]
    [EmailAddress(ErrorMessage = "Ingresa un correo electrónico válido.")]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;
}
