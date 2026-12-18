using System.ComponentModel.DataAnnotations;

namespace TimeCapsule.Models.ViewModels.Account;

public sealed class RotateRecoveryCodesViewModel
{
    [Required(ErrorMessage = "Ingresa tu contraseña actual para continuar.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña actual")]
    public string CurrentPassword { get; set; } = string.Empty;
}
