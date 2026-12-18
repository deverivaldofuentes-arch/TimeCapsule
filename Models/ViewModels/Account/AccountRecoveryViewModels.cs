using System.ComponentModel.DataAnnotations;

namespace TimeCapsule.Models.ViewModels.Account;

/// <summary>
/// Formulario para solicitar recuperación de contraseña; exige identificador, teléfono internacional y código de recuperación con longitudes acotadas.
/// </summary>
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

/// <summary>
/// Formulario para renovar códigos de recuperación, validando identificador y teléfono internacional.
/// </summary>
public sealed class AccountRecoveryCodeRenewalRequestViewModel
{
    [Required(ErrorMessage = "Ingresa tu correo electrónico o nombre de usuario.")]
    [StringLength(256, ErrorMessage = "El identificador no puede superar 256 caracteres.")]
    [Display(Name = "Correo electrónico o nombre de usuario")]
    public string Identifier { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa el teléfono internacional registrado.")]
    [RegularExpression(@"^\+[1-9]\d{7,14}$", ErrorMessage = "Ingresa un teléfono internacional válido en formato + seguido de 8 a 15 dígitos.")]
    [Display(Name = "Teléfono internacional")]
    public string PhoneNumber { get; set; } = string.Empty;
}

/// <summary>
/// Formulario para verificar el teléfono en una solicitud; valida credencial de continuación y código numérico de ocho dígitos.
/// </summary>
public sealed class AccountRecoveryPhoneProofViewModel
{
    [Required]
    public Guid RequestId { get; set; }

    [Required(ErrorMessage = "Ingresa la credencial de continuación.")]
    [StringLength(64, MinimumLength = 40)]
    [DataType(DataType.Password)]
    [Display(Name = "Credencial de continuación")]
    public string ContinuationCredential { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa el código de ocho dígitos enviado por WhatsApp.")]
    [RegularExpression(@"^\d{8}$", ErrorMessage = "Ingresa el código de ocho dígitos.")]
    [DataType(DataType.Password)]
    [Display(Name = "Código de verificación")]
    public string VerificationCode { get; set; } = string.Empty;
}

/// <summary>
/// Formulario para establecer una contraseña tras recuperar la cuenta; requiere confirmación coincidente.
/// </summary>
public sealed class RecoveryPasswordResetViewModel
{
    [Required(ErrorMessage = "Ingresa la nueva contraseña.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contraseña")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma la nueva contraseña.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Las contraseñas no coinciden.")]
    [Display(Name = "Confirmar nueva contraseña")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

/// <summary>
/// Formulario para reemplazar una contraseña temporal; requiere entre 8 y 100 caracteres y confirmación coincidente.
/// </summary>
public sealed class TemporaryPasswordChangeViewModel
{
    [Required(ErrorMessage = "Ingresa una contraseña definitiva.")]
    [StringLength(100, MinimumLength = 8)]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contraseña")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma tu contraseña.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Las contraseñas no coinciden.")]
    [Display(Name = "Confirmar nueva contraseña")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

/// <summary>
/// Formulario de cambio de contraseña autenticado; solicita contraseña actual y una nueva de 8 a 100 caracteres confirmada.
/// </summary>
public sealed class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Ingresa tu contraseña actual.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña actual")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingresa una nueva contraseña.")]
    [StringLength(100, MinimumLength = 8)]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contraseña")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma la nueva contraseña.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Las contraseñas no coinciden.")]
    [Display(Name = "Confirmar nueva contraseña")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
