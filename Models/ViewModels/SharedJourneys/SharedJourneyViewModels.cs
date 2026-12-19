using System.ComponentModel.DataAnnotations;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.ViewModels.SharedJourneys;

/// <summary>
/// Formulario para crear un recorrido compartido; exige nombre de 2 a 150 caracteres y limita la descripción a 2000.
/// </summary>
public sealed class CreateSharedJourneyViewModel
{
    [Required(ErrorMessage = "El nombre del recorrido es obligatorio.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 150 caracteres.")]
    [Display(Name = "Nombre del recorrido")]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "La descripción no puede superar los 2000 caracteres.")]
    [Display(Name = "Descripción")]
    public string? Description { get; set; }
}

/// <summary>
/// Formulario para invitar una cuenta registrada a un recorrido; valida correo y rol permitido.
/// </summary>
public sealed class InviteSharedJourneyMemberViewModel
{
    public int SharedJourneyId { get; set; }

    [Required(ErrorMessage = "Selecciona una cuenta registrada.")]
    public Guid? InvitedUserId { get; set; }

    [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
    [EmailAddress(ErrorMessage = "Ingresa un correo electrónico válido.")]
    [StringLength(256)]
    [Display(Name = "Correo electrónico de una cuenta registrada")]
    public string Email { get; set; } = string.Empty;

    [EnumDataType(typeof(SharedJourneyRole), ErrorMessage = "Selecciona un rol válido.")]
    [Display(Name = "Rol")]
    public SharedJourneyRole Role { get; set; } = SharedJourneyRole.Reader;
}

/// <summary>
/// Datos de la página de recorridos compartidos, con recorridos accesibles e invitaciones pendientes.
/// </summary>
public sealed class SharedJourneyIndexViewModel
{
    public IReadOnlyList<SharedJourneyListItemViewModel> Journeys { get; set; } = [];

    public IReadOnlyList<PendingJourneyInvitationViewModel> Invitations { get; set; } = [];
}

/// <summary>
/// Recorrido compartido resumido para su listado, con rol actual, miembros y objetivos.
/// </summary>
public sealed class SharedJourneyListItemViewModel
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public SharedJourneyRole CurrentUserRole { get; set; }

    public int MemberCount { get; set; }

    public int GoalCount { get; set; }

    public bool IsArchived { get; set; }
}

/// <summary>
/// Invitación pendiente a un recorrido, presentada a la persona invitada.
/// </summary>
public sealed class PendingJourneyInvitationViewModel
{
    public int Id { get; set; }

    public int SharedJourneyId { get; set; }

    public string JourneyName { get; set; } = string.Empty;

    public string? JourneyDescription { get; set; }

    public string InvitedByDisplayName { get; set; } = string.Empty;

    public string InvitedByUserName { get; set; } = string.Empty;

    public string InvitedByEmail { get; set; } = string.Empty;

    public SharedJourneyRole Role { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
}

/// <summary>
/// Datos de detalle de un recorrido compartido, miembros, objetivos, invitaciones y formulario de invitación.
/// </summary>
public sealed class SharedJourneyDetailsViewModel
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsArchived { get; set; }

    public SharedJourneyRole CurrentUserRole { get; set; }

    public bool CanManage { get; set; }

    public IReadOnlyList<SharedJourneyMemberViewModel> Members { get; set; } = [];

    public IReadOnlyList<SharedJourneyGoalViewModel> Goals { get; set; } = [];

    public IReadOnlyList<SharedJourneyInvitationViewModel> Invitations { get; set; } = [];

    public InviteSharedJourneyMemberViewModel Invite { get; set; } = new();
}

/// <summary>
/// Miembro de un recorrido compartido, con identidad y rol asignado.
/// </summary>
public sealed class SharedJourneyMemberViewModel
{
    public Guid UserId { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public SharedJourneyRole Role { get; set; }
}

/// <summary>
/// Objetivo de un recorrido compartido presentado en su página de detalle.
/// </summary>
public sealed class SharedJourneyGoalViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public GoalStatus Status { get; set; }

    public int Progress { get; set; }
}

/// <summary>
/// Invitación emitida para un recorrido, con destinatario, rol y vencimiento.
/// </summary>
public sealed class SharedJourneyInvitationViewModel
{
    public int Id { get; set; }

    public string InvitedEmail { get; set; } = string.Empty;

    public string? InvitedUserName { get; set; }

    public string InvitedByDisplayName { get; set; } = string.Empty;

    public SharedJourneyRole Role { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
}

