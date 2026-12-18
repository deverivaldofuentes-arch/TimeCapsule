using System.ComponentModel.DataAnnotations;

namespace TimeCapsule.Models.ViewModels.Account;

/// <summary>
/// Formulario para renovar códigos de recuperación, protegido por la contraseña actual obligatoria.
/// </summary>
public sealed class RotateRecoveryCodesViewModel
{
    [Required(ErrorMessage = "Ingresa tu contraseña actual para continuar.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña actual")]
    public string CurrentPassword { get; set; } = string.Empty;
}
