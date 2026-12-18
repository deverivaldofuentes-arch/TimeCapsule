using System.ComponentModel.DataAnnotations;

namespace TimeCapsule.Models.ViewModels.Account;

/// <summary>
/// Formulario de registro; valida nombre, identificador permitido, correo, teléfono internacional y contraseña de al menos ocho caracteres con confirmación.
/// </summary>
public class RegisterViewModel
{
    [Required(ErrorMessage = "Ingresa tu nombre visible.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre visible debe tener entre 2 y 100 caracteres.")]
    [Display(Name = "Nombre visible")]
    public string DisplayName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa un nombre de usuario.")]
    [StringLength(30, MinimumLength = 3, ErrorMessage = "El nombre de usuario debe tener entre 3 y 30 caracteres.")]
    [RegularExpression(@"^[a-zA-Z0-9._-]+$", ErrorMessage = "Usa solo letras, números, punto, guion o guion bajo.")]
    [Display(Name = "Nombre de usuario")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa tu correo electrónico.")]
    [EmailAddress(ErrorMessage = "Ingresa un correo electrónico válido.")]
    [StringLength(256, ErrorMessage = "El correo electrónico no puede superar los 256 caracteres.")]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa tu teléfono en formato internacional, por ejemplo +59170000000.")]
    [RegularExpression(@"^\+[1-9]\d{7,14}$", ErrorMessage = "Ingresa un teléfono internacional válido en formato + seguido de 8 a 15 dígitos.")]
    [Display(Name = "Teléfono internacional")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa una contraseña.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma tu contraseña.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
    [Display(Name = "Confirmar contraseña")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}
