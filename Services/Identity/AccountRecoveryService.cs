using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Services.Security;

namespace TimeCapsule.Services.Identity;

public sealed class AccountRecoveryService : IAccountRecoveryService
{
    private const int IdentifierAttemptLimit = 5;
    private const int IpAttemptLimit = 15;
    private static readonly TimeSpan AttemptWindow = TimeSpan.FromMinutes(15);
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RecoveryCodeService _recoveryCodeService;
    private readonly AccountRecoveryOptions _options;
    private readonly ILogger<AccountRecoveryService> _logger;

    public AccountRecoveryService(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        RecoveryCodeService recoveryCodeService,
        IOptions<AccountRecoveryOptions> options,
        ILogger<AccountRecoveryService> logger)
    {
        _db = db;
        _userManager = userManager;
        _recoveryCodeService = recoveryCodeService;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<AccountRecoveryOperationResult> RequestAsync(
        string identifier,
        string phoneNumber,
        string recoveryCode,
        string ipHash,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        await ExpireExpiredRequestsAsync(cancellationToken);
        var normalizedIdentifier = identifier.Trim();
        var inputIdentifierHash = SecurityHash.Sha256NormalizedIdentifier(normalizedIdentifier);
        var attempt = new AccountRecoveryAttempt
        {
            Id = Guid.NewGuid(),
            IdentifierHash = inputIdentifierHash,
            IpHash = ipHash,
            AttemptedAt = now,
            Outcome = "Received"
        };
        _db.AccountRecoveryAttempts.Add(attempt);

        var windowStart = now - AttemptWindow;
        var ipCount = await _db.AccountRecoveryAttempts.CountAsync(
            item => item.IpHash == ipHash && item.AttemptedAt >= windowStart,
            cancellationToken);

        if (ipCount >= IpAttemptLimit)
        {
            attempt.Outcome = "RateLimited";
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogWarning("Account recovery request rate limit reached.");
            return GenericSuccess();
        }

        var user = await FindUserAsync(normalizedIdentifier, cancellationToken);
        var identifierHash = user is null
            ? inputIdentifierHash
            : SecurityHash.Sha256($"account:{user.Id:N}");
        attempt.IdentifierHash = identifierHash;

        var identifierCount = await _db.AccountRecoveryAttempts.CountAsync(
            item => item.IdentifierHash == identifierHash && item.AttemptedAt >= windowStart,
            cancellationToken);
        if (identifierCount >= IdentifierAttemptLimit)
        {
            attempt.Outcome = "RateLimited";
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogWarning("Account recovery request rate limit reached.");
            return GenericSuccess();
        }

        if (user is null ||
            !PhoneNumbersMatch(user.PhoneNumber, phoneNumber))
        {
            attempt.Outcome = "NoMatch";
            await _db.SaveChangesAsync(cancellationToken);
            return GenericSuccess();
        }

        var code = await _recoveryCodeService.FindAvailableCodeAsync(
            user,
            recoveryCode.Trim(),
            cancellationToken);
        if (code is null)
        {
            attempt.Outcome = "NoMatch";
            await _db.SaveChangesAsync(cancellationToken);
            return GenericSuccess();
        }

        var credential = CreateCredential();
        var request = new AccountRecoveryRequest
        {
            Id = Guid.NewGuid(),
            RequestedUserId = user.Id,
            IdentifierHash = identifierHash,
            Status = AccountRecoveryStatus.Pending,
            RequestedAt = now,
            UpdatedAt = now,
            TokenHash = SecurityHash.Sha256(credential),
            TokenExpiresAt = now.AddMinutes(Math.Clamp(_options.ContinuationLifetimeMinutes, 5, 1440)),
            Version = Guid.NewGuid()
        };

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        code.ReservedByRequestId = request.Id;
        code.Version = Guid.NewGuid();

        var priorRequests = await _db.AccountRecoveryRequests
            .Where(item =>
                item.RequestedUserId == user.Id &&
                (item.Status == AccountRecoveryStatus.Pending ||
                 item.Status == AccountRecoveryStatus.Approved ||
                 item.Status == AccountRecoveryStatus.ManualReview))
            .ToListAsync(cancellationToken);
        foreach (var prior in priorRequests)
        {
            prior.Status = AccountRecoveryStatus.Cancelled;
            prior.TokenHash = null;
            prior.TokenExpiresAt = null;
            prior.UpdatedAt = now;
            prior.Version = Guid.NewGuid();
            await ReleaseReservationAsync(prior.Id, cancellationToken);
        }

        _db.AccountRecoveryRequests.Add(request);
        _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
        {
            Id = Guid.NewGuid(),
            RecoveryRequestId = request.Id,
            TargetUserId = user.Id,
            Action = "Created",
            Outcome = "Pending",
            OccurredAt = now,
            Details = "Solicitud local creada con código de recuperación."
        });
        attempt.Outcome = "Created";

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogWarning("Concurrent recovery-code reservation was rejected.");
            return GenericSuccess();
        }

        return new AccountRecoveryOperationResult(
            true,
            RequestId: request.Id,
            ContinuationCredential: credential);
    }

    public async Task<int> ExpireExpiredRequestsAsync(
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var expiredRequests = await _db.AccountRecoveryRequests
            .Where(request =>
                (request.Status == AccountRecoveryStatus.Pending ||
                 request.Status == AccountRecoveryStatus.Approved ||
                 request.Status == AccountRecoveryStatus.ManualReview) &&
                request.TokenExpiresAt <= now)
            .ToListAsync(cancellationToken);

        foreach (var request in expiredRequests)
        {
            request.Status = AccountRecoveryStatus.Expired;
            request.TokenHash = null;
            request.TokenExpiresAt = null;
            request.UpdatedAt = now;
            request.Version = Guid.NewGuid();
            await ReleaseReservationAsync(request.Id, cancellationToken);
            _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
            {
                Id = Guid.NewGuid(),
                RecoveryRequestId = request.Id,
                TargetUserId = request.RequestedUserId,
                Action = "Expired",
                Outcome = "Expired",
                OccurredAt = now,
                Details = "La credencial de continuación expiró."
            });
        }

        if (expiredRequests.Count > 0)
        {
            try
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                _db.ChangeTracker.Clear();
                _logger.LogWarning("A recovery request changed while expiration cleanup was running.");
                return 0;
            }
        }

        return expiredRequests.Count;
    }

    public async Task<AccountRecoveryOperationResult> ApproveAsync(
        Guid requestId,
        Guid adminUserId,
        string justification,
        CancellationToken cancellationToken = default)
    {
        var request = await _db.AccountRecoveryRequests
            .Include(item => item.RequestedUser)
            .SingleOrDefaultAsync(item => item.Id == requestId, cancellationToken);

        if (request is null)
        {
            return Failure("Solicitud no encontrada.");
        }

        if (request.RequestedUserId == adminUserId)
        {
            return Failure("Un administrador no puede aprobar su propia solicitud.");
        }

        if (request.Status is not (AccountRecoveryStatus.Pending or AccountRecoveryStatus.ManualReview))
        {
            return Failure("La solicitud ya fue procesada.");
        }

        if (request.Status == AccountRecoveryStatus.ManualReview &&
            request.AssignedAdminUserId == adminUserId)
        {
            return Failure("La verificación manual requiere un segundo administrador.");
        }

        if (string.IsNullOrWhiteSpace(justification))
        {
            return Failure("Registra el motivo de la decisión.");
        }

        var now = DateTimeOffset.UtcNow;
        if (request.TokenExpiresAt is null || request.TokenExpiresAt <= now)
        {
            await ExpireRequestAsync(request, now, cancellationToken);
            return Failure("La solicitud venció; la persona debe iniciar una nueva solicitud.");
        }

        var reservedCode = await _db.AccountRecoveryCodes
            .SingleOrDefaultAsync(
                code => code.ReservedByRequestId == request.Id &&
                    code.ConsumedAt == null &&
                    code.RevokedAt == null,
                cancellationToken);
        if (reservedCode is null || request.RequestedUser is null)
        {
            return Failure("La solicitud ya no tiene un código de recuperación disponible.");
        }

        request.Status = AccountRecoveryStatus.Approved;
        request.AssignedAdminUserId ??= adminUserId;
        request.ReviewedByAdminUserId = adminUserId;
        request.ApprovedAt = now;
        request.ReviewJustification = justification.Trim();
        request.UpdatedAt = now;
        request.Version = Guid.NewGuid();
        _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
        {
            Id = Guid.NewGuid(),
            RecoveryRequestId = request.Id,
            TargetUserId = request.RequestedUserId,
            ActorUserId = adminUserId,
            Action = "Approved",
            Outcome = "Approved",
            OccurredAt = now,
            Details = justification.Trim()
        });

        if (!await SaveWithConcurrencyHandlingAsync(cancellationToken))
        {
            return Failure("La solicitud cambió durante la revisión. Recarga el detalle e inténtalo nuevamente.");
        }

        return new AccountRecoveryOperationResult(true, RequestId: request.Id);
    }

    public async Task<AccountRecoveryOperationResult> MarkForManualReviewAsync(
        Guid requestId,
        Guid adminUserId,
        string justification,
        CancellationToken cancellationToken = default)
    {
        var request = await _db.AccountRecoveryRequests
            .SingleOrDefaultAsync(item => item.Id == requestId, cancellationToken);
        if (request is null)
        {
            return Failure("Solicitud no encontrada.");
        }

        if (request.Status != AccountRecoveryStatus.Pending)
        {
            return Failure("Solo se pueden derivar solicitudes pendientes.");
        }

        if (request.RequestedUserId == adminUserId)
        {
            return Failure("Un administrador no puede revisar su propia solicitud.");
        }

        if (string.IsNullOrWhiteSpace(justification))
        {
            return Failure("Registra el motivo de la revisión manual.");
        }

        var now = DateTimeOffset.UtcNow;
        request.Status = AccountRecoveryStatus.ManualReview;
        request.AssignedAdminUserId = adminUserId;
        request.ReviewedByAdminUserId = adminUserId;
        request.ReviewJustification = justification.Trim();
        request.UpdatedAt = now;
        request.Version = Guid.NewGuid();
        _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
        {
            Id = Guid.NewGuid(),
            RecoveryRequestId = request.Id,
            TargetUserId = request.RequestedUserId,
            ActorUserId = adminUserId,
            Action = "ManualReviewRequested",
            Outcome = "RequiresSecondAdmin",
            OccurredAt = now,
            Details = justification.Trim()
        });

        if (!await SaveWithConcurrencyHandlingAsync(cancellationToken))
        {
            return Failure("La solicitud cambió durante la revisión. Recarga el detalle e inténtalo nuevamente.");
        }

        return new AccountRecoveryOperationResult(true, RequestId: request.Id);
    }

    public async Task<AccountRecoveryOperationResult> RejectAsync(
        Guid requestId,
        Guid adminUserId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var request = await _db.AccountRecoveryRequests
            .SingleOrDefaultAsync(item => item.Id == requestId, cancellationToken);
        if (request is null)
        {
            return Failure("Solicitud no encontrada.");
        }

        if (request.Status is not (AccountRecoveryStatus.Pending or AccountRecoveryStatus.ManualReview))
        {
            return Failure("La solicitud ya fue procesada.");
        }

        if (request.RequestedUserId == adminUserId)
        {
            return Failure("Un administrador no puede resolver su propia solicitud.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return Failure("Registra el motivo del rechazo.");
        }

        var now = DateTimeOffset.UtcNow;
        request.Status = AccountRecoveryStatus.Rejected;
        request.ReviewedByAdminUserId = adminUserId;
        request.RejectedAt = now;
        request.RejectionReason = reason.Trim();
        request.TokenHash = null;
        request.TokenExpiresAt = null;
        request.UpdatedAt = now;
        request.Version = Guid.NewGuid();
        await ReleaseReservationAsync(request.Id, cancellationToken);
        _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
        {
            Id = Guid.NewGuid(),
            RecoveryRequestId = request.Id,
            TargetUserId = request.RequestedUserId,
            ActorUserId = adminUserId,
            Action = "Rejected",
            Outcome = "Rejected",
            OccurredAt = now,
            Details = reason.Trim()
        });

        if (!await SaveWithConcurrencyHandlingAsync(cancellationToken))
        {
            return Failure("La solicitud cambió durante la revisión. Recarga el detalle e inténtalo nuevamente.");
        }

        return new AccountRecoveryOperationResult(true, RequestId: request.Id);
    }

    public async Task<AccountRecoveryOperationResult> ResetPasswordAsync(
        Guid requestId,
        string continuationCredential,
        string newPassword,
        string ipHash,
        CancellationToken cancellationToken = default)
    {
        if (requestId == Guid.Empty || string.IsNullOrWhiteSpace(continuationCredential))
        {
            return Failure("La solicitud o credencial no es válida.");
        }

        var request = await _db.AccountRecoveryRequests
            .Include(item => item.RequestedUser)
            .SingleOrDefaultAsync(item => item.Id == requestId, cancellationToken);
        if (request?.RequestedUser is null ||
            request.Status != AccountRecoveryStatus.Approved ||
            !CredentialMatches(request.TokenHash, continuationCredential) ||
            request.TokenExpiresAt is null ||
            request.TokenExpiresAt <= DateTimeOffset.UtcNow)
        {
            if (request?.Status == AccountRecoveryStatus.Approved &&
                request.TokenExpiresAt <= DateTimeOffset.UtcNow)
            {
                await ExpireRequestAsync(request, DateTimeOffset.UtcNow, cancellationToken);
            }

            return Failure("La solicitud o credencial no es válida o ha expirado.");
        }

        var user = request.RequestedUser;
        var reservedCode = await _db.AccountRecoveryCodes
            .SingleOrDefaultAsync(
                code => code.ReservedByRequestId == request.Id &&
                    code.ConsumedAt == null &&
                    code.RevokedAt == null,
                cancellationToken);
        if (reservedCode is null)
        {
            return Failure("La solicitud o credencial no es válida o ha expirado.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var identityToken = await _userManager.GeneratePasswordResetTokenAsync(user);
            var resetResult = await _userManager.ResetPasswordAsync(user, identityToken, newPassword);
            if (!resetResult.Succeeded)
            {
                var message = resetResult.Errors.Any(error =>
                    error.Code is "PasswordTooShort" or "PasswordRequiresDigit" or
                        "PasswordRequiresLower" or "PasswordRequiresUpper" or
                        "PasswordRequiresNonAlphanumeric" or "PasswordRequiresUniqueChars")
                    ? "La contraseña no cumple las políticas de seguridad configuradas."
                    : "No fue posible actualizar la contraseña.";
                await transaction.RollbackAsync(cancellationToken);
                return Failure(message);
            }

            var stampResult = await _userManager.UpdateSecurityStampAsync(user);
            if (!stampResult.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);
                return Failure("No fue posible invalidar las sesiones anteriores.");
            }

            var now = DateTimeOffset.UtcNow;
            request.Status = AccountRecoveryStatus.Used;
            request.TokenUsedAt = now;
            request.TokenHash = null;
            request.UpdatedAt = now;
            request.Version = Guid.NewGuid();
            reservedCode.ConsumedAt = now;
            reservedCode.Version = Guid.NewGuid();

            var otherRequests = await _db.AccountRecoveryRequests
                .Where(item =>
                    item.RequestedUserId == user.Id &&
                    item.Id != request.Id &&
                    (item.Status == AccountRecoveryStatus.Pending ||
                     item.Status == AccountRecoveryStatus.Approved ||
                     item.Status == AccountRecoveryStatus.ManualReview))
                .ToListAsync(cancellationToken);
            foreach (var otherRequest in otherRequests)
            {
                otherRequest.Status = AccountRecoveryStatus.Cancelled;
                otherRequest.TokenHash = null;
                otherRequest.TokenExpiresAt = null;
                otherRequest.UpdatedAt = now;
                otherRequest.Version = Guid.NewGuid();
                await ReleaseReservationAsync(otherRequest.Id, cancellationToken);
            }

            _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
            {
                Id = Guid.NewGuid(),
                RecoveryRequestId = request.Id,
                TargetUserId = user.Id,
                ActorUserId = user.Id,
                Action = "PasswordChanged",
                Outcome = "Success",
                OccurredAt = now,
                IpHash = ipHash
            });

            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogWarning("A concurrent account recovery operation was rejected.");
            return Failure("La solicitud ya fue procesada. Vuelve a iniciar el proceso si aún necesitas ayuda.");
        }

        _logger.LogInformation("Account recovery completed for user {UserId}.", user.Id);
        return new AccountRecoveryOperationResult(true, RequestId: request.Id);
    }

    private async Task<ApplicationUser?> FindUserAsync(
        string identifier,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(identifier);
        return user ?? await _userManager.FindByNameAsync(identifier);
    }

    private async Task ReleaseReservationAsync(
        Guid requestId,
        CancellationToken cancellationToken)
    {
        var codes = await _db.AccountRecoveryCodes
            .Where(code =>
                code.ReservedByRequestId == requestId &&
                code.ConsumedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var code in codes)
        {
            code.ReservedByRequestId = null;
            code.Version = Guid.NewGuid();
        }
    }

    private async Task ExpireRequestAsync(
        AccountRecoveryRequest request,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        request.Status = AccountRecoveryStatus.Expired;
        request.TokenHash = null;
        request.TokenExpiresAt = null;
        request.UpdatedAt = now;
        request.Version = Guid.NewGuid();
        await ReleaseReservationAsync(request.Id, cancellationToken);
        _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
        {
            Id = Guid.NewGuid(),
            RecoveryRequestId = request.Id,
            TargetUserId = request.RequestedUserId,
            Action = "Expired",
            Outcome = "Expired",
            OccurredAt = now,
            Details = "La credencial de continuación expiró."
        });
        await SaveWithConcurrencyHandlingAsync(cancellationToken);
    }

    private async Task<bool> SaveWithConcurrencyHandlingAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogWarning("A concurrent account recovery update was rejected.");
            return false;
        }
    }

    private static bool PhoneNumbersMatch(string? stored, string supplied)
    {
        static string Normalize(string value) =>
            new(value.Where(char.IsDigit).ToArray());

        return !string.IsNullOrWhiteSpace(stored) &&
            Normalize(stored) == Normalize(supplied);
    }

    private static string CreateCredential() =>
        WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

    private static bool CredentialMatches(string? storedHash, string credential)
    {
        if (string.IsNullOrWhiteSpace(storedHash))
        {
            return false;
        }

        var suppliedHash = SecurityHash.Sha256(credential);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(storedHash),
            Encoding.UTF8.GetBytes(suppliedHash));
    }

    private static AccountRecoveryOperationResult GenericSuccess() =>
        new(
            true,
            RequestId: Guid.NewGuid(),
            ContinuationCredential: CreateCredential());

    private static AccountRecoveryOperationResult Failure(string message) =>
        new(false, message);
}
