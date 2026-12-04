using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.SharedJourneys;
using TimeCapsule.Services.Email;

namespace TimeCapsule.Services.SharedJourneys;

public sealed class SharedJourneyService : ISharedJourneyService
{
    private static readonly TimeSpan InvitationLifetime = TimeSpan.FromDays(7);

    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<SharedJourneyService> _logger;

    public SharedJourneyService(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IEmailSender emailSender,
        ILogger<SharedJourneyService> logger)
    {
        _db = db;
        _userManager = userManager;
        _emailSender = emailSender;
        _logger = logger;
    }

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
                InvitedByDisplayName = i.InvitedByUser.DisplayName,
                Role = i.Role,
                ExpiresAt = i.ExpiresAt!.Value
            })
            .ToListAsync(cancellationToken);

        return new SharedJourneyIndexViewModel
        {
            Journeys = journeys,
            Invitations = invitations
        };
    }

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

    public async Task<SharedJourneyOperationResult> InviteAsync(
        int journeyId,
        Guid userId,
        InviteSharedJourneyMemberViewModel model,
        string token,
        string acceptUrl,
        CancellationToken cancellationToken = default)
    {
        if (model.SharedJourneyId != journeyId ||
            model.Role is not (SharedJourneyRole.Editor or SharedJourneyRole.Reader))
        {
            return SharedJourneyOperationResult.Invalid("Los datos de invitación no son válidos.");
        }

        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(acceptUrl))
        {
            return SharedJourneyOperationResult.Invalid("No se pudo preparar un enlace seguro de invitación.");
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

        if (!_emailSender.IsConfigured)
        {
            return SharedJourneyOperationResult.Invalid(
                "No se envió la invitación: configura un proveedor de correo operativo e inténtalo nuevamente.");
        }

        var normalizedEmail = _userManager.NormalizeEmail(model.Email.Trim());
        var invitedUser = await _db.Users
            .SingleOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);
        if (invitedUser is null || invitedUser.Email is null)
        {
            return SharedJourneyOperationResult.Invalid(
                "Solo se puede invitar una cuenta ya registrada con un correo válido.");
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
        await _db.Invitations
            .Where(i =>
                i.SharedJourneyId == journeyId &&
                i.InvitedEmail == invitedUser.Email.ToLowerInvariant() &&
                i.Status == InvitationStatus.Pending &&
                i.ExpiresAt <= now)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(i => i.Status, InvitationStatus.Expired)
                    .SetProperty(i => i.TokenHash, (string?)null),
                cancellationToken);

        var invitation = new Invitation
        {
            SharedJourneyId = journeyId,
            InvitedByUserId = userId,
            InvitedEmail = invitedUser.Email.Trim().ToLowerInvariant(),
            InvitedUserId = invitedUser.Id,
            Role = model.Role,
            TokenHash = HashToken(token),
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

        var safeUrl = System.Text.Encodings.Web.HtmlEncoder.Default.Encode(acceptUrl);
        var body = $"""
            <p>Has sido invitado a participar en el recorrido compartido <strong>{System.Text.Encodings.Web.HtmlEncoder.Default.Encode(journey.Name)}</strong>.</p>
            <p>Tu rol será {model.Role}. La invitación vence el {invitation.ExpiresAt:dd/MM/yyyy HH:mm} UTC.</p>
            <p><a href="{safeUrl}">Revisar invitación</a></p>
            """;

        var sendResult = await _emailSender.SendEmailAsync(
            invitedUser.Email,
            "Invitación a un recorrido compartido de TimeCapsule",
            body,
            cancellationToken);

        if (!sendResult.Succeeded)
        {
            invitation.Status = InvitationStatus.Revoked;
            invitation.TokenHash = null;
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogWarning(
                "La invitación {InvitationId} del recorrido {JourneyId} fue revocada porque el envío de correo falló.",
                invitation.Id,
                journeyId);
            return SharedJourneyOperationResult.Invalid(
                sendResult.ProviderConfigured
                    ? "El proveedor de correo no pudo entregar la invitación. No se creó una invitación activa."
                    : "No se envió la invitación porque no hay un proveedor de correo configurado.");
        }

        _logger.LogInformation(
            "Invitación {InvitationId} creada para recorrido {JourneyId} por usuario {UserId}.",
            invitation.Id,
            journeyId,
            userId);
        return SharedJourneyOperationResult.Success(journeyId);
    }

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

    public Task<SharedJourneyOperationResult> AcceptInvitationAsync(
        Guid userId,
        string token,
        CancellationToken cancellationToken = default) =>
        CompleteInvitationAsync(userId, token, accept: true, cancellationToken);

    public Task<SharedJourneyOperationResult> RejectInvitationAsync(
        Guid userId,
        string token,
        CancellationToken cancellationToken = default) =>
        CompleteInvitationAsync(userId, token, accept: false, cancellationToken);

    private async Task<SharedJourneyOperationResult> CompleteInvitationAsync(
        Guid userId,
        string token,
        bool accept,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return SharedJourneyOperationResult.Invalid("El enlace de invitación no es válido.");
        }

        var tokenHash = HashToken(token);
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
                i => i.TokenHash == tokenHash &&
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
                StringComparison.OrdinalIgnoreCase) ||
            !TokenMatches(invitation.TokenHash, tokenHash))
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

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static bool TokenMatches(string? storedHash, string suppliedHash)
    {
        if (string.IsNullOrWhiteSpace(storedHash))
        {
            return false;
        }

        try
        {
            return CryptographicOperations.FixedTimeEquals(
                Convert.FromHexString(storedHash),
                Convert.FromHexString(suppliedHash));
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static string? NormalizeDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : description.Trim();
}
