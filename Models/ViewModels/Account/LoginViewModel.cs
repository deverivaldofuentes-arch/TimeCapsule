using System.ComponentModel.DataAnnotations;

namespace TimeCapsule.Models.ViewModels.Account;

/// <summary>
/// Formulario de inicio de sesión con correo y contraseña obligatorios, opción de recordar sesión y URL de retorno.
/// </summary>
public class LoginViewModel
{
    [Required(ErrorMessage = "Ingresa tu correo electrónico.")]
    [EmailAddress(ErrorMessage = "Ingresa un correo electrónico válido.")]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa tu contraseña.")]
    [StringLength(256, ErrorMessage = "La contraseña ingresada excede la longitud permitida.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Recordarme en este dispositivo")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}
