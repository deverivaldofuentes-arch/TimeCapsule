using System.ComponentModel.DataAnnotations;

namespace TimeCapsule.Models.ViewModels.Account;

public sealed class AccountRecoveryRequestViewModel
{
    [Required(ErrorMessage = "Ingresa tu correo electrónico o nombre de usuario.")]
    [StringLength(256, ErrorMessage = "El identificador no puede superar 256 caracteres.")]
    [Display(Name = "Correo electrónico o nombre de usuario")]
    public string Identifier { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa el teléfono internacional registrado.")]
    [RegularExpression(@"^\+[1-9]\d{7,14}$", ErrorMessage = "Ingresa un teléfono internacional válido en formato + seguido de 8 a 15 dígitos.")]
    [Display(Name = "Teléfono internacional")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa uno de tus códigos de recuperación.")]
    [StringLength(64, MinimumLength = 20, ErrorMessage = "El código no tiene un formato válido.")]
    [Display(Name = "Código de recuperación")]
    public string RecoveryCode { get; set; } = string.Empty;
}

public sealed class AccountRecoveryResetViewModel
{
    [Required]
    [Display(Name = "Identificador de solicitud")]
    public Guid RequestId { get; set; }

    [Required(ErrorMessage = "Ingresa la credencial de continuación recibida.")]
    [StringLength(64, MinimumLength = 40, ErrorMessage = "La credencial no tiene un formato válido.")]
    [DataType(DataType.Password)]
    [Display(Name = "Credencial de continuación")]
    public string ContinuationCredential { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa una contraseña.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contraseña")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma tu contraseña.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Las contraseñas no coinciden.")]
    [Display(Name = "Confirmar nueva contraseña")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
