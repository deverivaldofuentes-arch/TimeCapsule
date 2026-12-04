using System.ComponentModel.DataAnnotations;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Models.ViewModels.SharedJourneys;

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

public sealed class InviteSharedJourneyMemberViewModel
{
    public int SharedJourneyId { get; set; }

    [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
    [EmailAddress(ErrorMessage = "Ingresa un correo electrónico válido.")]
    [StringLength(256)]
    [Display(Name = "Correo electrónico de una cuenta registrada")]
    public string Email { get; set; } = string.Empty;

    [EnumDataType(typeof(SharedJourneyRole), ErrorMessage = "Selecciona un rol válido.")]
    [Display(Name = "Rol")]
    public SharedJourneyRole Role { get; set; } = SharedJourneyRole.Reader;
}

public sealed class SharedJourneyIndexViewModel
{
    public IReadOnlyList<SharedJourneyListItemViewModel> Journeys { get; set; } = [];

    public IReadOnlyList<PendingJourneyInvitationViewModel> Invitations { get; set; } = [];
}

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

public sealed class PendingJourneyInvitationViewModel
{
    public int Id { get; set; }

    public int SharedJourneyId { get; set; }

    public string JourneyName { get; set; } = string.Empty;

    public string InvitedByDisplayName { get; set; } = string.Empty;

    public SharedJourneyRole Role { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
}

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

public sealed class SharedJourneyMemberViewModel
{
    public Guid UserId { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public SharedJourneyRole Role { get; set; }
}

public sealed class SharedJourneyGoalViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public GoalStatus Status { get; set; }

    public int Progress { get; set; }
}

public sealed class SharedJourneyInvitationViewModel
{
    public int Id { get; set; }

    public string InvitedEmail { get; set; } = string.Empty;

    public string InvitedByDisplayName { get; set; } = string.Empty;

    public SharedJourneyRole Role { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
}

public sealed class AcceptJourneyInvitationViewModel
{
    [Required]
    public string Token { get; set; } = string.Empty;
}
