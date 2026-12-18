using Microsoft.EntityFrameworkCore;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.Goals;
using TimeCapsule.Models.ViewModels.Users;

namespace TimeCapsule.Services.Goals;

public sealed class GoalInvitationService : IGoalInvitationService
{
    private readonly ApplicationDbContext _db;
    private readonly GoalAuthorizationService _authorization;
    private readonly ILogger<GoalInvitationService> _logger;

    public GoalInvitationService(
        ApplicationDbContext db,
        GoalAuthorizationService authorization,
        ILogger<GoalInvitationService> logger)
    {
        _db = db;
        _authorization = authorization;
        _logger = logger;
    }

    public async Task<IReadOnlyList<RegisteredUserSearchItemViewModel>> SearchUsersAsync(
        Guid currentUserId,
        string? query,
        CancellationToken cancellationToken = default)
    {
        var term = query?.Trim() ?? string.Empty;
        Guid? parsedId = Guid.TryParse(term, out var id) ? id : null;

        var users = _db.Users
            .AsNoTracking()
            .Where(u => u.Id != currentUserId);

        if (!string.IsNullOrWhiteSpace(term))
        {
            users = users.Where(u =>
                EF.Functions.ILike(u.DisplayName, $"%{term}%") ||
                (parsedId.HasValue && u.Id == parsedId.Value));
        }

        var found = await users
            .OrderBy(u => u.DisplayName)
            .Take(10)
            .Select(u => new { u.Id, u.DisplayName })
            .ToListAsync(cancellationToken);

        return found
            .Select(u => new RegisteredUserSearchItemViewModel
            {
                Id = u.Id,
                DisplayName = u.DisplayName,
                PublicIdentifier = u.Id.ToString("N")[..8]
            })
            .ToList();
    }

    public async Task<GoalFetchResult<IReadOnlyList<RegisteredUserSearchItemViewModel>>> GetAvailableUsersAsync(
        int goalId,
        Guid currentUserId,
        string? query,
        CancellationToken cancellationToken = default)
    {
        var goal = await _db.Goals
            .AsNoTracking()
            .Where(g => g.Id == goalId)
            .Select(g => new { g.OwnerId, g.SharedJourneyId, g.Status })
            .SingleOrDefaultAsync(cancellationToken);

        if (goal is null)
        {
            return new GoalFetchResult<IReadOnlyList<RegisteredUserSearchItemViewModel>>(
                GoalOperationStatus.NotFound);
        }

        var permissions = await _authorization.GetPermissionsForGoalAsync(
            goal.OwnerId,
            goal.SharedJourneyId,
            currentUserId,
            cancellationToken,
            goalId);

        if (!permissions.CanEdit)
        {
            return new GoalFetchResult<IReadOnlyList<RegisteredUserSearchItemViewModel>>(
                GoalOperationStatus.Forbidden);
        }

        if (!goal.SharedJourneyId.HasValue)
        {
            return new GoalFetchResult<IReadOnlyList<RegisteredUserSearchItemViewModel>>(
                GoalOperationStatus.ValidationFailed);
        }

        if (goal.Status != GoalStatus.Active)
        {
            return new GoalFetchResult<IReadOnlyList<RegisteredUserSearchItemViewModel>>(
                GoalOperationStatus.ValidationFailed);
        }

        var participantIds = await _db.GoalParticipants
            .Where(p => p.GoalId == goalId)
            .Select(p => p.UserId)
            .ToListAsync(cancellationToken);
        var pendingIds = await _db.GoalInvitations
            .Where(i =>
                i.GoalId == goalId &&
                i.Status == GoalInvitationStatus.Pending &&
                i.ExpiresAt > DateTimeOffset.UtcNow)
            .Select(i => i.InvitedUserId)
            .ToListAsync(cancellationToken);

        var excludedIds = participantIds
            .Concat(pendingIds)
            .Append(goal.OwnerId)
            .Distinct()
            .ToHashSet();

        var term = query?.Trim() ?? string.Empty;
        Guid? parsedId = Guid.TryParse(term, out var id) ? id : null;

        var users = _db.Users
            .AsNoTracking()
            .Where(u => !excludedIds.Contains(u.Id));

        if (!string.IsNullOrWhiteSpace(term))
        {
            users = users.Where(u =>
                EF.Functions.ILike(u.DisplayName, $"%{term}%") ||
                (parsedId.HasValue && u.Id == parsedId.Value));
        }

        var found = await users
            .OrderBy(u => u.DisplayName)
            .Take(10)
            .Select(u => new { u.Id, u.DisplayName })
            .ToListAsync(cancellationToken);

        var result = found
            .Select(u => new RegisteredUserSearchItemViewModel
            {
                Id = u.Id,
                DisplayName = u.DisplayName,
                PublicIdentifier = u.Id.ToString("N")[..8]
            })
            .ToList();

        return new GoalFetchResult<IReadOnlyList<RegisteredUserSearchItemViewModel>>(
            GoalOperationStatus.Succeeded,
            result);
    }

    public async Task<GoalInvitationOperationResult> InviteUsersAsync(
        int goalId,
        Guid currentUserId,
        CreateGoalInvitationsViewModel model,
        CancellationToken cancellationToken = default)
    {
        var goal = await _db.Goals
            .Where(g => g.Id == goalId)
            .SingleOrDefaultAsync(cancellationToken);
        if (goal is null)
        {
            return GoalInvitationOperationResult.NotFound();
        }

        var permissions = await _authorization.GetPermissionsForGoalAsync(
            goal.OwnerId,
            goal.SharedJourneyId,
            currentUserId,
            cancellationToken,
            goalId);
        if (!permissions.CanEdit)
        {
            return GoalInvitationOperationResult.Forbidden();
        }

        if (!goal.SharedJourneyId.HasValue)
        {
            return GoalInvitationOperationResult.ValidationFailed(
                "Las invitaciones directas solo están disponibles para objetivos compartidos.");
        }

        if (goal.Status != GoalStatus.Active)
        {
            return GoalInvitationOperationResult.ValidationFailed(
                "Solo se pueden invitar usuarios a objetivos activos.");
        }

        if (model.Role != GoalParticipantRole.Editor &&
            model.Role != GoalParticipantRole.Reader)
        {
            return GoalInvitationOperationResult.ValidationFailed(
                "Selecciona un rol válido.");
        }

        var userIds = model.UserIds
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();
        if (userIds.Count == 0)
        {
            return GoalInvitationOperationResult.ValidationFailed(
                "Selecciona al menos un usuario registrado.");
        }

        if (userIds.Count > 20)
        {
            return GoalInvitationOperationResult.ValidationFailed(
                "Puedes invitar como máximo 20 usuarios por solicitud.");
        }

        var existingIds = await _db.Users
            .Where(u => userIds.Contains(u.Id))
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);
        if (existingIds.Count != userIds.Count)
        {
            return GoalInvitationOperationResult.ValidationFailed(
                "Uno o más usuarios seleccionados ya no existen.");
        }

        if (userIds.Contains(goal.OwnerId))
        {
            return GoalInvitationOperationResult.ValidationFailed(
                "No puedes invitar al propietario del objetivo.");
        }

        var participantIds = await _db.GoalParticipants
            .Where(p => p.GoalId == goalId)
            .Select(p => p.UserId)
            .ToListAsync(cancellationToken);
        if (userIds.Any(participantIds.Contains))
        {
            return GoalInvitationOperationResult.Conflict(
                "Uno o más usuarios ya participan en el objetivo.");
        }

        var now = DateTimeOffset.UtcNow;
        var duplicateIds = await _db.GoalInvitations
            .Where(i =>
                i.GoalId == goalId &&
                i.Status == GoalInvitationStatus.Pending &&
                i.ExpiresAt > now &&
                userIds.Contains(i.InvitedUserId))
            .Select(i => i.InvitedUserId)
            .ToListAsync(cancellationToken);
        if (duplicateIds.Count > 0)
        {
            return GoalInvitationOperationResult.Conflict(
                "Uno o más usuarios ya tienen una invitación pendiente.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var invitationIds = new List<Guid>();
        foreach (var userId in userIds)
        {
            var invitation = new GoalInvitation
            {
                Id = Guid.NewGuid(),
                GoalId = goalId,
                InvitedByUserId = currentUserId,
                InvitedUserId = userId,
                Role = model.Role,
                Status = GoalInvitationStatus.Pending,
                CreatedAt = now,
                ExpiresAt = now.AddDays(7)
            };
            await _db.GoalInvitations.AddAsync(invitation, cancellationToken);
            invitationIds.Add(invitation.Id);
        }

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation(
            "Usuario {InviterId} creó {Count} invitaciones para el objetivo {GoalId}.",
            currentUserId,
            invitationIds.Count,
            goalId);

        return GoalInvitationOperationResult.Ok(goalId, invitationIds);
    }

    public async Task<GoalFetchResult<IReadOnlyList<GoalInvitationViewModel>>> GetGoalInvitationsAsync(
        int goalId,
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        var goal = await _db.Goals
            .AsNoTracking()
            .Where(g => g.Id == goalId)
            .Select(g => new { g.OwnerId, g.SharedJourneyId, g.Title })
            .SingleOrDefaultAsync(cancellationToken);
        if (goal is null)
        {
            return new GoalFetchResult<IReadOnlyList<GoalInvitationViewModel>>(GoalOperationStatus.NotFound);
        }

        var permissions = await _authorization.GetPermissionsForGoalAsync(
            goal.OwnerId,
            goal.SharedJourneyId,
            currentUserId,
            cancellationToken,
            goalId);
        if (!permissions.CanView)
        {
            return new GoalFetchResult<IReadOnlyList<GoalInvitationViewModel>>(GoalOperationStatus.Forbidden);
        }

        var invitations = await _db.GoalInvitations
            .AsNoTracking()
            .Where(i => i.GoalId == goalId)
            .Include(i => i.InvitedByUser)
            .Include(i => i.InvitedUser)
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new GoalInvitationViewModel
            {
                Id = i.Id,
                GoalId = i.GoalId,
                GoalTitle = goal.Title,
                InvitedByName = i.InvitedByUser.DisplayName,
                InvitedUserName = i.InvitedUser.DisplayName,
                Role = i.Role,
                Status = i.Status,
                CreatedAt = i.CreatedAt,
                ExpiresAt = i.ExpiresAt,
                RespondedAt = i.RespondedAt
            })
            .ToListAsync(cancellationToken);

        return new GoalFetchResult<IReadOnlyList<GoalInvitationViewModel>>(
            GoalOperationStatus.Succeeded,
            invitations);
    }

    public async Task<GoalFetchResult<IReadOnlyList<GoalParticipantViewModel>>> GetGoalParticipantsAsync(
        int goalId,
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        var goal = await _db.Goals
            .AsNoTracking()
            .Where(g => g.Id == goalId)
            .Select(g => new { g.OwnerId, g.SharedJourneyId })
            .SingleOrDefaultAsync(cancellationToken);
        if (goal is null)
        {
            return new GoalFetchResult<IReadOnlyList<GoalParticipantViewModel>>(GoalOperationStatus.NotFound);
        }

        var permissions = await _authorization.GetPermissionsForGoalAsync(
            goal.OwnerId,
            goal.SharedJourneyId,
            currentUserId,
            cancellationToken,
            goalId);
        if (!permissions.CanView)
        {
            return new GoalFetchResult<IReadOnlyList<GoalParticipantViewModel>>(GoalOperationStatus.Forbidden);
        }

        var participants = await _db.GoalParticipants
            .AsNoTracking()
            .Where(p => p.GoalId == goalId)
            .Include(p => p.User)
            .OrderBy(p => p.JoinedAt)
            .Select(p => new GoalParticipantViewModel
            {
                UserId = p.UserId,
                DisplayName = p.User.DisplayName,
                Role = p.Role,
                JoinedAt = p.JoinedAt
            })
            .ToListAsync(cancellationToken);

        return new GoalFetchResult<IReadOnlyList<GoalParticipantViewModel>>(
            GoalOperationStatus.Succeeded,
            participants);
    }

    public async Task<IReadOnlyList<GoalInvitationViewModel>> GetMyInvitationsAsync(
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        await ExpirePendingInvitationsAsync(now, cancellationToken);

        return await _db.GoalInvitations
            .AsNoTracking()
            .Where(i => i.InvitedUserId == currentUserId)
            .Include(i => i.Goal)
            .Include(i => i.InvitedByUser)
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new GoalInvitationViewModel
            {
                Id = i.Id,
                GoalId = i.GoalId,
                GoalTitle = i.Goal.Title,
                InvitedByName = i.InvitedByUser.DisplayName,
                InvitedUserName = i.InvitedUser.DisplayName,
                Role = i.Role,
                Status = i.Status,
                CreatedAt = i.CreatedAt,
                ExpiresAt = i.ExpiresAt,
                RespondedAt = i.RespondedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<GoalInvitationOperationResult> AcceptAsync(
        Guid invitationId,
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        var invitation = await _db.GoalInvitations
            .Include(i => i.Goal)
            .SingleOrDefaultAsync(i => i.Id == invitationId, cancellationToken);
        if (invitation is null)
        {
            return GoalInvitationOperationResult.NotFound();
        }

        if (invitation.InvitedUserId != currentUserId)
        {
            return GoalInvitationOperationResult.Forbidden();
        }

        var now = DateTimeOffset.UtcNow;
        if (invitation.Status != GoalInvitationStatus.Pending ||
            invitation.ExpiresAt <= now)
        {
            if (invitation.Status == GoalInvitationStatus.Pending)
            {
                invitation.Status = GoalInvitationStatus.Expired;
                invitation.RespondedAt = now;
                await _db.SaveChangesAsync(cancellationToken);
            }

            return GoalInvitationOperationResult.ValidationFailed(
                "La invitación no está pendiente o ha expirado.");
        }

        if (invitation.Goal.Status != GoalStatus.Active)
        {
            return GoalInvitationOperationResult.ValidationFailed(
                "El objetivo ya no está activo.");
        }

        var alreadyParticipant = await _db.GoalParticipants
            .AnyAsync(p => p.GoalId == invitation.GoalId && p.UserId == currentUserId, cancellationToken);
        if (alreadyParticipant)
        {
            invitation.Status = GoalInvitationStatus.Accepted;
            invitation.RespondedAt = now;
            await _db.SaveChangesAsync(cancellationToken);
            return GoalInvitationOperationResult.Conflict(
                "Ya participas en este objetivo.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        await _db.GoalParticipants.AddAsync(new GoalParticipant
        {
            GoalId = invitation.GoalId,
            UserId = currentUserId,
            Role = invitation.Role,
            JoinedAt = now
        }, cancellationToken);

        invitation.Status = GoalInvitationStatus.Accepted;
        invitation.RespondedAt = now;
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation(
            "Usuario {UserId} aceptó la invitación {InvitationId} al objetivo {GoalId}.",
            currentUserId,
            invitationId,
            invitation.GoalId);

        return GoalInvitationOperationResult.Ok(invitation.GoalId);
    }

    public async Task<GoalInvitationOperationResult> RejectAsync(
        Guid invitationId,
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        var invitation = await _db.GoalInvitations
            .SingleOrDefaultAsync(i => i.Id == invitationId, cancellationToken);
        if (invitation is null)
        {
            return GoalInvitationOperationResult.NotFound();
        }

        if (invitation.InvitedUserId != currentUserId)
        {
            return GoalInvitationOperationResult.Forbidden();
        }

        if (invitation.Status != GoalInvitationStatus.Pending ||
            invitation.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            return GoalInvitationOperationResult.ValidationFailed(
                "La invitación no está pendiente.");
        }

        var now = DateTimeOffset.UtcNow;
        invitation.Status = GoalInvitationStatus.Rejected;
        invitation.RespondedAt = now;
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Usuario {UserId} rechazó la invitación {InvitationId}.",
            currentUserId,
            invitationId);

        return GoalInvitationOperationResult.Ok(invitation.GoalId);
    }

    public async Task<GoalInvitationOperationResult> RevokeAsync(
        Guid invitationId,
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        var invitation = await _db.GoalInvitations
            .Include(i => i.Goal)
            .SingleOrDefaultAsync(i => i.Id == invitationId, cancellationToken);
        if (invitation is null)
        {
            return GoalInvitationOperationResult.NotFound();
        }

        var permissions = await _authorization.GetPermissionsForGoalAsync(
            invitation.Goal.OwnerId,
            invitation.Goal.SharedJourneyId,
            currentUserId,
            cancellationToken,
            invitation.GoalId);
        if (!permissions.CanEdit)
        {
            return GoalInvitationOperationResult.Forbidden();
        }

        if (invitation.Status != GoalInvitationStatus.Pending)
        {
            return GoalInvitationOperationResult.ValidationFailed(
                "Solo se pueden revocar invitaciones pendientes.");
        }

        var now = DateTimeOffset.UtcNow;
        invitation.Status = GoalInvitationStatus.Revoked;
        invitation.RespondedAt = now;
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Usuario {UserId} revocó la invitación {InvitationId}.",
            currentUserId,
            invitationId);

        return GoalInvitationOperationResult.Ok(invitation.GoalId);
    }

    private async Task ExpirePendingInvitationsAsync(
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var expired = await _db.GoalInvitations
            .Where(i =>
                i.Status == GoalInvitationStatus.Pending &&
                i.ExpiresAt <= now)
            .ToListAsync(cancellationToken);

        foreach (var invitation in expired)
        {
            invitation.Status = GoalInvitationStatus.Expired;
            invitation.RespondedAt = now;
        }

        if (expired.Count > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
    }
}
