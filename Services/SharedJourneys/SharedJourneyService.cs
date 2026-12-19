using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.SharedJourneys;

namespace TimeCapsule.Services.SharedJourneys;

/// <summary>
/// Servicio de aplicación que implementa la lógica del dominio representado por SharedJourneyService. Coordina consultas y persistencia mediante las dependencias inyectadas y prepara resultados para los controladores.
/// </summary>
public sealed class SharedJourneyService : ISharedJourneyService
{
    private static readonly TimeSpan InvitationLifetime = TimeSpan.FromDays(7);

    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<SharedJourneyService> _logger;

    /// <summary>
    /// Ejecuta la operación SharedJourneyService con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="db">Entrada utilizada por SharedJourneyService.</param>
    /// <param name="userManager">Entrada utilizada por SharedJourneyService.</param>
    /// <param name="logger">Entrada utilizada por SharedJourneyService.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public SharedJourneyService(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        ILogger<SharedJourneyService> logger)
    {
        _db = db;
        _userManager = userManager;
        _logger = logger;
    }

    /// <summary>
    /// Ejecuta la operación GetIndexAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="userId">Entrada utilizada por GetIndexAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetIndexAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<SharedJourneyIndexViewModel> GetIndexAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var journeys = await _db.SharedJourneyMembers
            .AsNoTracking()
            .Where(m => m.UserId == userId)
            .OrderBy(m => m.SharedJourney.IsArchived)
            .ThenBy(m => m.SharedJourney.Name)
            .Select(m => new SharedJourneyListItemViewModel
            {
                Id = m.SharedJourneyId,
                Name = m.SharedJourney.Name,
                Description = m.SharedJourney.Description,
                CurrentUserRole = m.Role,
                MemberCount = m.SharedJourney.Members.Count,
                GoalCount = m.SharedJourney.Goals.Count,
                IsArchived = m.SharedJourney.IsArchived
            })
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var invitations = await _db.Invitations
            .AsNoTracking()
            .Where(i =>
                i.InvitedUserId == userId &&
                i.Status == InvitationStatus.Pending &&
                i.ExpiresAt > now)
            .OrderBy(i => i.ExpiresAt)
            .Select(i => new PendingJourneyInvitationViewModel
            {
                Id = i.Id,
                SharedJourneyId = i.SharedJourneyId,
                JourneyName = i.SharedJourney.Name,
                JourneyDescription = i.SharedJourney.Description,
                InvitedByDisplayName = i.InvitedByUser.DisplayName,
                InvitedByUserName = i.InvitedByUser.UserName ?? string.Empty,
                InvitedByEmail = i.InvitedByUser.Email ?? string.Empty,
                Role = i.Role,
                CreatedAt = i.CreatedAt,
                ExpiresAt = i.ExpiresAt!.Value
            })
            .ToListAsync(cancellationToken);

        return new SharedJourneyIndexViewModel
        {
            Journeys = journeys,
            Invitations = invitations
        };
    }

    /// <summary>
    /// Ejecuta la operación CreateAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Persiste los cambios mediante Entity Framework Core al invocar SaveChangesAsync.
    /// </summary>
    /// <param name="userId">Entrada utilizada por CreateAsync.</param>
    /// <param name="model">Entrada utilizada por CreateAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por CreateAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<SharedJourneyOperationResult> CreateAsync(
        Guid userId,
        CreateSharedJourneyViewModel model,
        CancellationToken cancellationToken = default)
    {
        var name = model.Name?.Trim() ?? string.Empty;
        if (name.Length is < 2 or > 150)
        {
            return SharedJourneyOperationResult.Invalid("El nombre debe tener entre 2 y 150 caracteres.");
        }

        var now = DateTimeOffset.UtcNow;
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var journey = new SharedJourney
        {
            Name = name,
            Description = NormalizeDescription(model.Description),
            OwnerId = userId,
            CreatedAt = now,
            UpdatedAt = now,
            IsArchived = false
        };

        journey.Members.Add(new SharedJourneyMember
        {
            UserId = userId,
            Role = SharedJourneyRole.Owner,
            JoinedAt = now
        });

        _db.SharedJourneys.Add(journey);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation("Recorrido compartido {JourneyId} creado por usuario {UserId}.", journey.Id, userId);
        return SharedJourneyOperationResult.Success(journey.Id);
    }

    /// <summary>
    /// Ejecuta la operación GetDetailsAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="journeyId">Entrada utilizada por GetDetailsAsync.</param>
    /// <param name="userId">Entrada utilizada por GetDetailsAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetDetailsAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<SharedJourneyFetchResult<SharedJourneyDetailsViewModel>> GetDetailsAsync(
        int journeyId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var role = await GetMemberRoleAsync(journeyId, userId, cancellationToken);
        if (!role.HasValue)
        {
            return new SharedJourneyFetchResult<SharedJourneyDetailsViewModel>(
                SharedJourneyOperationStatus.NotFound);
        }

        var journey = await _db.SharedJourneys
            .AsNoTracking()
            .Where(j => j.Id == journeyId)
            .Select(j => new
            {
                j.Id,
                j.Name,
                j.Description,
                j.IsArchived,
                Members = j.Members
                    .OrderBy(m => m.Role)
                    .ThenBy(m => m.User.DisplayName)
                    .Select(m => new SharedJourneyMemberViewModel
                    {
                        UserId = m.UserId,
                        DisplayName = m.User.DisplayName,
                        Email = m.User.Email ?? string.Empty,
                        Role = m.Role
                    })
                    .ToList(),
                Goals = j.Goals
                    .OrderByDescending(g => g.UpdatedAt)
                    .Select(g => new SharedJourneyGoalViewModel
                    {
                        Id = g.Id,
                        Title = g.Title,
                        Status = g.Status,
                        Progress = g.Progress
                    })
                    .ToList(),
                Invitations = j.Invitations
                    .Where(i => i.Status == InvitationStatus.Pending && i.ExpiresAt > DateTimeOffset.UtcNow)
                    .OrderBy(i => i.ExpiresAt)
                    .Select(i => new SharedJourneyInvitationViewModel
                    {
                        Id = i.Id,
                        InvitedEmail = i.InvitedEmail,
                        InvitedUserName = i.InvitedUser != null ? i.InvitedUser.UserName : null,
                        InvitedByDisplayName = i.InvitedByUser.DisplayName,
                        Role = i.Role,
                        ExpiresAt = i.ExpiresAt!.Value
                    })
                    .ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (journey is null)
        {
            return new SharedJourneyFetchResult<SharedJourneyDetailsViewModel>(
                SharedJourneyOperationStatus.NotFound);
        }

        return new SharedJourneyFetchResult<SharedJourneyDetailsViewModel>(
            SharedJourneyOperationStatus.Succeeded,
            new SharedJourneyDetailsViewModel
            {
                Id = journey.Id,
                Name = journey.Name,
                Description = journey.Description,
                IsArchived = journey.IsArchived,
                CurrentUserRole = role.Value,
                CanManage = role == SharedJourneyRole.Owner,
                Members = journey.Members,
                Goals = journey.Goals,
                Invitations = role == SharedJourneyRole.Owner ? journey.Invitations : [],
                Invite = new InviteSharedJourneyMemberViewModel { SharedJourneyId = journeyId }
            });
    }

    /// <summary>
    /// Ejecuta la operación InviteAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="journeyId">Entrada utilizada por InviteAsync.</param>
    /// <param name="userId">Entrada utilizada por InviteAsync.</param>
    /// <param name="model">Entrada utilizada por InviteAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por InviteAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<SharedJourneyOperationResult> InviteAsync(
        int journeyId,
        Guid userId,
        InviteSharedJourneyMemberViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (model.SharedJourneyId != journeyId ||
            model.Role is not (SharedJourneyRole.Editor or SharedJourneyRole.Reader))
        {
            return SharedJourneyOperationResult.Invalid("Los datos de invitación no son válidos.");
        }

        var journey = await _db.SharedJourneys
            .SingleOrDefaultAsync(j => j.Id == journeyId, cancellationToken);
        if (journey is null)
        {
            return SharedJourneyOperationResult.NotFound();
        }

        if (!await IsOwnerAsync(journeyId, userId, cancellationToken))
        {
            return SharedJourneyOperationResult.Forbidden();
        }

        if (journey.IsArchived)
        {
            return SharedJourneyOperationResult.Invalid("No se pueden invitar participantes a un recorrido archivado.");
        }

        var invitedUser = model.InvitedUserId.HasValue
            ? await _db.Users.SingleOrDefaultAsync(
                u => u.Id == model.InvitedUserId.Value,
                cancellationToken)
            : null;
        if (invitedUser is null || invitedUser.Email is null)
        {
            return SharedJourneyOperationResult.Invalid(
                "Solo se puede invitar una cuenta ya registrada con un correo válido.");
        }

        var normalizedEmail = _userManager.NormalizeEmail(model.Email.Trim());
        if (normalizedEmail is null ||
            !string.Equals(invitedUser.NormalizedEmail, normalizedEmail, StringComparison.Ordinal))
        {
            return SharedJourneyOperationResult.Invalid(
                "Selecciona una cuenta que coincida con el correo electrónico.");
        }

        if (invitedUser.Id == userId)
        {
            return SharedJourneyOperationResult.Invalid("No puedes invitarte a ti mismo.");
        }

        var isMember = await _db.SharedJourneyMembers
            .AnyAsync(m => m.SharedJourneyId == journeyId && m.UserId == invitedUser.Id, cancellationToken);
        if (isMember)
        {
            return SharedJourneyOperationResult.Invalid("Esta persona ya pertenece al recorrido.");
        }

        var now = DateTimeOffset.UtcNow;
        var existingInvitations = await _db.Invitations
            .Where(i =>
                i.SharedJourneyId == journeyId &&
                i.InvitedUserId == invitedUser.Id &&
                i.Status == InvitationStatus.Pending)
            .ToListAsync(cancellationToken);

        foreach (var existing in existingInvitations.Where(item =>
                     item.ExpiresAt is null || item.ExpiresAt <= now))
        {
            existing.Status = InvitationStatus.Expired;
            existing.TokenHash = null;
        }

        if (existingInvitations.Any(item => item.ExpiresAt > now))
        {
            return SharedJourneyOperationResult.Conflict(
                "Ya existe una invitación pendiente para esta cuenta en este recorrido.");
        }

        var invitation = new Invitation
        {
            SharedJourneyId = journeyId,
            InvitedByUserId = userId,
            InvitedEmail = invitedUser.Email.Trim().ToLowerInvariant(),
            InvitedUserId = invitedUser.Id,
            Role = model.Role,
            TokenHash = null,
            Status = InvitationStatus.Pending,
            CreatedAt = now,
            ExpiresAt = now.Add(InvitationLifetime)
        };

        _db.Invitations.Add(invitation);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            _db.Entry(invitation).State = EntityState.Detached;
            return SharedJourneyOperationResult.Conflict(
                "Ya existe una invitación pendiente para ese correo en este recorrido.");
        }

        _logger.LogInformation(
            "Invitation {InvitationId} stored for shared journey {JourneyId} by user {UserId}.",
            invitation.Id,
            journeyId,
            userId);
        return SharedJourneyOperationResult.Success(journeyId);
    }

    /// <summary>
    /// Ejecuta la operación ChangeMemberRoleAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Persiste los cambios mediante Entity Framework Core al invocar SaveChangesAsync. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="journeyId">Entrada utilizada por ChangeMemberRoleAsync.</param>
    /// <param name="userId">Entrada utilizada por ChangeMemberRoleAsync.</param>
    /// <param name="memberUserId">Entrada utilizada por ChangeMemberRoleAsync.</param>
    /// <param name="role">Entrada utilizada por ChangeMemberRoleAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por ChangeMemberRoleAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    /// <summary>
    /// Ejecuta la operación ChangeMemberRoleAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Persiste los cambios mediante Entity Framework Core al invocar SaveChangesAsync. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="journeyId">Entrada utilizada por ChangeMemberRoleAsync.</param>
    /// <param name="userId">Entrada utilizada por ChangeMemberRoleAsync.</param>
    /// <param name="memberUserId">Entrada utilizada por ChangeMemberRoleAsync.</param>
    /// <param name="role">Entrada utilizada por ChangeMemberRoleAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por ChangeMemberRoleAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<SharedJourneyOperationResult> ChangeMemberRoleAsync(
        int journeyId,
        Guid userId,
        Guid memberUserId,
        SharedJourneyRole role,
        CancellationToken cancellationToken = default)
    {
        if (role is not (SharedJourneyRole.Editor or SharedJourneyRole.Reader))
        {
            return SharedJourneyOperationResult.Invalid("El rol seleccionado no se puede asignar.");
        }

        if (!await IsOwnerAsync(journeyId, userId, cancellationToken))
        {
            return await JourneyExistsAsync(journeyId, cancellationToken)
                ? SharedJourneyOperationResult.Forbidden()
                : SharedJourneyOperationResult.NotFound();
        }

        var member = await _db.SharedJourneyMembers
            .SingleOrDefaultAsync(
                m => m.SharedJourneyId == journeyId && m.UserId == memberUserId,
                cancellationToken);
        if (member is null)
        {
            return SharedJourneyOperationResult.NotFound();
        }

        if (member.Role == SharedJourneyRole.Owner)
        {
            return SharedJourneyOperationResult.Invalid("La propiedad del recorrido no se puede transferir desde esta pantalla.");
        }

        member.Role = role;
        await _db.SaveChangesAsync(cancellationToken);
        return SharedJourneyOperationResult.Success(journeyId);
    }

    /// <summary>
    /// Ejecuta la operación RevokeInvitationAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Persiste los cambios mediante Entity Framework Core al invocar SaveChangesAsync. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="journeyId">Entrada utilizada por RevokeInvitationAsync.</param>
    /// <param name="userId">Entrada utilizada por RevokeInvitationAsync.</param>
    /// <param name="invitationId">Entrada utilizada por RevokeInvitationAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por RevokeInvitationAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<SharedJourneyOperationResult> RevokeInvitationAsync(
        int journeyId,
        Guid userId,
        int invitationId,
        CancellationToken cancellationToken = default)
    {
        if (!await IsOwnerAsync(journeyId, userId, cancellationToken))
        {
            return await JourneyExistsAsync(journeyId, cancellationToken)
                ? SharedJourneyOperationResult.Forbidden()
                : SharedJourneyOperationResult.NotFound();
        }

        var invitation = await _db.Invitations
            .SingleOrDefaultAsync(
                i => i.Id == invitationId && i.SharedJourneyId == journeyId,
                cancellationToken);
        if (invitation is null)
        {
            return SharedJourneyOperationResult.NotFound();
        }

        if (invitation.Status != InvitationStatus.Pending)
        {
            return SharedJourneyOperationResult.Conflict("Solo se pueden revocar invitaciones pendientes.");
        }

        invitation.Status = InvitationStatus.Revoked;
        invitation.TokenHash = null;
        await _db.SaveChangesAsync(cancellationToken);
        return SharedJourneyOperationResult.Success(journeyId);
    }

    /// <summary>
    /// Ejecuta la operación AcceptInvitationAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Persiste los cambios mediante Entity Framework Core al invocar SaveChangesAsync. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="userId">Entrada utilizada por AcceptInvitationAsync.</param>
    /// <param name="invitationId">Entrada utilizada por AcceptInvitationAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por AcceptInvitationAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public Task<SharedJourneyOperationResult> AcceptInvitationAsync(
        Guid userId,
        int invitationId,
        CancellationToken cancellationToken = default) =>
        CompleteInvitationAsync(userId, invitationId, accept: true, cancellationToken);

    /// <summary>
    /// Ejecuta la operación RejectInvitationAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Persiste los cambios mediante Entity Framework Core al invocar SaveChangesAsync. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="userId">Entrada utilizada por RejectInvitationAsync.</param>
    /// <param name="invitationId">Entrada utilizada por RejectInvitationAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por RejectInvitationAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public Task<SharedJourneyOperationResult> RejectInvitationAsync(
        Guid userId,
        int invitationId,
        CancellationToken cancellationToken = default) =>
        CompleteInvitationAsync(userId, invitationId, accept: false, cancellationToken);

    private async Task<SharedJourneyOperationResult> CompleteInvitationAsync(
        Guid userId,
        int invitationId,
        bool accept,
        CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.Id, u.Email, u.NormalizedEmail })
            .SingleOrDefaultAsync(cancellationToken);
        if (user?.Email is null)
        {
            return SharedJourneyOperationResult.Forbidden();
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var invitation = await _db.Invitations
            .SingleOrDefaultAsync(
                i => i.Id == invitationId &&
                    i.InvitedUserId == userId &&
                    i.Status == InvitationStatus.Pending,
                cancellationToken);

        if (invitation is null)
        {
            return SharedJourneyOperationResult.NotFound();
        }

        var now = DateTimeOffset.UtcNow;
        if (invitation.ExpiresAt <= now)
        {
            invitation.Status = InvitationStatus.Expired;
            invitation.TokenHash = null;
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return SharedJourneyOperationResult.Invalid("La invitación venció.");
        }

        if (!string.Equals(
                invitation.InvitedEmail,
                user.Email.Trim(),
                StringComparison.OrdinalIgnoreCase))
        {
            return SharedJourneyOperationResult.Forbidden();
        }

        var journeyId = invitation.SharedJourneyId;
        if (accept)
        {
            var alreadyMember = await _db.SharedJourneyMembers
                .AnyAsync(m => m.SharedJourneyId == journeyId && m.UserId == userId, cancellationToken);
            if (alreadyMember)
            {
                invitation.Status = InvitationStatus.Accepted;
                invitation.AcceptedAt = now;
                invitation.TokenHash = null;
                await _db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return SharedJourneyOperationResult.Success(journeyId);
            }

            _db.SharedJourneyMembers.Add(new SharedJourneyMember
            {
                SharedJourneyId = journeyId,
                UserId = userId,
                Role = invitation.Role,
                JoinedAt = now
            });
            invitation.Status = InvitationStatus.Accepted;
            invitation.AcceptedAt = now;
        }
        else
        {
            invitation.Status = InvitationStatus.Rejected;
        }

        invitation.TokenHash = null;
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return SharedJourneyOperationResult.Success(journeyId);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await transaction.RollbackAsync(cancellationToken);
            return SharedJourneyOperationResult.Conflict(
                "La invitación ya fue procesada o la cuenta ya pertenece al recorrido.");
        }
    }

    private Task<SharedJourneyRole?> GetMemberRoleAsync(
        int journeyId,
        Guid userId,
        CancellationToken cancellationToken) =>
        _db.SharedJourneyMembers
            .AsNoTracking()
            .Where(m => m.SharedJourneyId == journeyId && m.UserId == userId)
            .Select(m => (SharedJourneyRole?)m.Role)
            .SingleOrDefaultAsync(cancellationToken);

    private Task<bool> IsOwnerAsync(int journeyId, Guid userId, CancellationToken cancellationToken) =>
        _db.SharedJourneyMembers
            .AnyAsync(
                m => m.SharedJourneyId == journeyId &&
                    m.UserId == userId &&
                    m.Role == SharedJourneyRole.Owner,
                cancellationToken);

    private Task<bool> JourneyExistsAsync(int journeyId, CancellationToken cancellationToken) =>
        _db.SharedJourneys.AnyAsync(j => j.Id == journeyId, cancellationToken);

    private static string? NormalizeDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : description.Trim();
}
