using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Services.Security;

namespace TimeCapsule.Services.Identity;

/// <summary>
/// Servicio de aplicación que implementa la lógica del dominio representado por AccountRecoveryPhoneProofService. Coordina consultas y persistencia mediante las dependencias inyectadas y prepara resultados para los controladores.
/// </summary>
public sealed class AccountRecoveryPhoneProofService : IAccountRecoveryPhoneProofService
{
    private const int MaximumFailedAttempts = 5;

    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IPasswordHasher<ApplicationUser> _passwordHasher;
    private readonly AccountRecoveryOptions _options;
    private readonly ILogger<AccountRecoveryPhoneProofService> _logger;

    /// <summary>
    /// Ejecuta la operación AccountRecoveryPhoneProofService con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="db">Entrada utilizada por AccountRecoveryPhoneProofService.</param>
    /// <param name="userManager">Entrada utilizada por AccountRecoveryPhoneProofService.</param>
    /// <param name="passwordHasher">Entrada utilizada por AccountRecoveryPhoneProofService.</param>
    /// <param name="options">Entrada utilizada por AccountRecoveryPhoneProofService.</param>
    /// <param name="logger">Entrada utilizada por AccountRecoveryPhoneProofService.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public AccountRecoveryPhoneProofService(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IPasswordHasher<ApplicationUser> passwordHasher,
        IOptions<AccountRecoveryOptions> options,
        ILogger<AccountRecoveryPhoneProofService> logger)
    {
        _db = db;
        _userManager = userManager;
        _passwordHasher = passwordHasher;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Ejecuta la operación IssueAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="requestId">Entrada utilizada por IssueAsync.</param>
    /// <param name="adminUserId">Entrada utilizada por IssueAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por IssueAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<AccountRecoveryPhoneProofResult> IssueAsync(
        Guid requestId,
        Guid adminUserId,
        CancellationToken cancellationToken = default)
    {
        var request = await _db.AccountRecoveryRequests
            .Include(item => item.RequestedUser)
            .SingleOrDefaultAsync(item => item.Id == requestId, cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var resetAuthorizationExpired =
            request?.RequestKind == AccountRecoveryRequestKind.PasswordRecovery &&
            request.PhoneProofVerifiedAt.HasValue &&
            request.PasswordResetAuthorizationExpiresAt.HasValue &&
            request.PasswordResetAuthorizationExpiresAt <= now;
        if (request?.RequestedUser is null ||
            request.RequestedUserId == adminUserId ||
            !CanIssueForRequest(request) ||
            request.TokenExpiresAt is null ||
            request.TokenExpiresAt <= now ||
            (request.PhoneProofVerifiedAt.HasValue && !resetAuthorizationExpired))
        {
            return Failure("No se puede emitir un código para esta solicitud.");
        }

        var user = request.RequestedUser;
        if (string.IsNullOrWhiteSpace(user.PhoneNumber))
        {
            return Failure("No se puede emitir el código: la cuenta no tiene un teléfono registrado.");
        }

        if (request.Status == AccountRecoveryStatus.ManualReview &&
            request.AssignedAdminUserId.HasValue &&
            request.AssignedAdminUserId != adminUserId)
        {
            return Failure("La solicitud ya está asignada a otro administrador.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var resendCooldown = TimeSpan.FromSeconds(
            Math.Clamp(_options.VerificationCodeResendCooldownSeconds, 10, 300));
        var recentlyIssued = await _db.AccountRecoveryVerificationChallenges
            .AnyAsync(challenge =>
                challenge.RecoveryRequestId == request.Id &&
                challenge.CreatedAt > now.Subtract(resendCooldown),
                cancellationToken);
        if (recentlyIssued)
        {
            return Failure("Ya se generó un OTP recientemente. Espera antes de solicitar otro código.");
        }

        var previousChallenges = await _db.AccountRecoveryVerificationChallenges
            .Where(item =>
                item.RecoveryRequestId == request.Id &&
                item.ConsumedAt == null &&
                item.RevokedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var previous in previousChallenges)
        {
            previous.RevokedAt = now;
            previous.Version = Guid.NewGuid();
        }
        if (resetAuthorizationExpired)
        {
            request.PhoneProofVerifiedAt = null;
            request.PasswordResetAuthorizationHash = null;
            request.PasswordResetAuthorizationExpiresAt = null;
            request.TokenExpiresAt = now.AddMinutes(
                Math.Clamp(_options.ContinuationLifetimeMinutes, 5, 1440));
        }

        var code = RandomNumberGenerator
            .GetInt32(0, 100_000_000)
            .ToString("D8", CultureInfo.InvariantCulture);
        var challenge = new AccountRecoveryVerificationChallenge
        {
            Id = Guid.NewGuid(),
            RecoveryRequestId = request.Id,
            CodeHash = _passwordHasher.HashPassword(user, code),
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(Math.Clamp(_options.VerificationCodeLifetimeMinutes, 1, 10)),
            CreatedByAdminUserId = adminUserId,
            Version = Guid.NewGuid()
        };

        if (request.Status == AccountRecoveryStatus.ManualReview)
        {
            request.AssignedAdminUserId ??= adminUserId;
            request.ReviewedByAdminUserId ??= adminUserId;
        }

        request.UpdatedAt = now;
        request.Version = Guid.NewGuid();
        _db.AccountRecoveryVerificationChallenges.Add(challenge);
        _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
        {
            Id = Guid.NewGuid(),
            RecoveryRequestId = request.Id,
            TargetUserId = request.RequestedUserId,
            ActorUserId = adminUserId,
            Action = "PhoneProofCodeIssued",
            Outcome = "PendingDelivery",
            OccurredAt = now,
            Details = $"Código de prueba emitido; vence {challenge.ExpiresAt:O}."
        });

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogWarning("A concurrent phone-proof challenge issuance was rejected.");
            return Failure("La solicitud cambió durante la operación. Recarga e inténtalo nuevamente.");
        }

        return new AccountRecoveryPhoneProofResult(
            true,
            ChallengeId: challenge.Id,
            VerificationCode: code,
            ExpiresAt: challenge.ExpiresAt);
    }

    /// <summary>
    /// Ejecuta la operación MarkDeliveredAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Persiste los cambios mediante Entity Framework Core al invocar SaveChangesAsync.
    /// </summary>
    /// <param name="requestId">Entrada utilizada por MarkDeliveredAsync.</param>
    /// <param name="challengeId">Entrada utilizada por MarkDeliveredAsync.</param>
    /// <param name="adminUserId">Entrada utilizada por MarkDeliveredAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por MarkDeliveredAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<AccountRecoveryPhoneProofResult> MarkDeliveredAsync(
        Guid requestId,
        Guid challengeId,
        Guid adminUserId,
        CancellationToken cancellationToken = default)
    {
        var challenge = await _db.AccountRecoveryVerificationChallenges
            .Include(item => item.RecoveryRequest)
                .ThenInclude(request => request.RequestedUser)
            .SingleOrDefaultAsync(item =>
                item.Id == challengeId &&
                item.RecoveryRequestId == requestId,
                cancellationToken);
        var now = DateTimeOffset.UtcNow;
        if (challenge?.RecoveryRequest.RequestedUser is null ||
            challenge.CreatedByAdminUserId != adminUserId ||
            challenge.DeliveredAt.HasValue ||
            challenge.ConsumedAt.HasValue ||
            challenge.RevokedAt.HasValue ||
            challenge.ExpiresAt <= now ||
            !CanDeliverForRequest(challenge.RecoveryRequest))
        {
            return Failure("No se puede registrar el envío de este código.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        challenge.DeliveredAt = now;
        challenge.DeliveredByAdminUserId = adminUserId;
        challenge.Version = Guid.NewGuid();
        _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
        {
            Id = Guid.NewGuid(),
            RecoveryRequestId = requestId,
            TargetUserId = challenge.RecoveryRequest.RequestedUserId,
            ActorUserId = adminUserId,
            Action = "PhoneProofCodeDelivered",
            Outcome = "ManualWhatsApp",
            OccurredAt = now,
            Details = "El administrador confirmó el envío manual al teléfono registrado de la cuenta."
        });

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogWarning("A concurrent phone-proof delivery update was rejected.");
            return Failure("La solicitud cambió durante la operación. Recarga e inténtalo nuevamente.");
        }

        return new AccountRecoveryPhoneProofResult(true);
    }

    /// <summary>
    /// Ejecuta la operación VerifyAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Aplica cambios al conjunto de entidades y los persiste según el flujo de la implementación.
    /// </summary>
    /// <param name="requestId">Entrada utilizada por VerifyAsync.</param>
    /// <param name="continuationCredential">Entrada utilizada por VerifyAsync.</param>
    /// <param name="verificationCode">Entrada utilizada por VerifyAsync.</param>
    /// <param name="ipHash">Entrada utilizada por VerifyAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por VerifyAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    /// <summary>
    /// Ejecuta la operación VerifyAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Aplica cambios al conjunto de entidades y los persiste según el flujo de la implementación.
    /// </summary>
    /// <param name="requestId">Entrada utilizada por VerifyAsync.</param>
    /// <param name="continuationCredential">Entrada utilizada por VerifyAsync.</param>
    /// <param name="verificationCode">Entrada utilizada por VerifyAsync.</param>
    /// <param name="ipHash">Entrada utilizada por VerifyAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por VerifyAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<AccountRecoveryPhoneProofResult> VerifyAsync(
        Guid requestId,
        string continuationCredential,
        string verificationCode,
        string ipHash,
        CancellationToken cancellationToken = default)
    {
        var request = await _db.AccountRecoveryRequests
            .Include(item => item.RequestedUser)
            .SingleOrDefaultAsync(item => item.Id == requestId, cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var resetAuthorizationExpired =
            request?.RequestKind == AccountRecoveryRequestKind.PasswordRecovery &&
            request.PhoneProofVerifiedAt.HasValue &&
            request.PasswordResetAuthorizationExpiresAt.HasValue &&
            request.PasswordResetAuthorizationExpiresAt <= now;
        if (request?.RequestedUser is null ||
            !CanVerifyForRequest(request) ||
            request.TokenExpiresAt is null ||
            request.TokenExpiresAt <= now ||
            !SecurityHash.MatchesSha256(request.TokenHash, continuationCredential) ||
            (request.PhoneProofVerifiedAt.HasValue && !resetAuthorizationExpired) ||
            verificationCode.Length != 8 ||
            verificationCode.Any(character => !char.IsAsciiDigit(character)))
        {
            return Failure("La solicitud expiró o no está disponible. Inicia nuevamente la recuperación.");
        }

        var challenge = await _db.AccountRecoveryVerificationChallenges
            .SingleOrDefaultAsync(item =>
                item.RecoveryRequestId == request.Id &&
                item.ConsumedAt == null &&
                item.RevokedAt == null,
                cancellationToken);
        if (challenge is null ||
            !challenge.DeliveredAt.HasValue ||
            challenge.FailedAttempts >= MaximumFailedAttempts)
        {
            return Failure("El código no es válido o la solicitud no está disponible.");
        }

        if (challenge.ExpiresAt <= now)
        {
            await using var expirationTransaction =
                await _db.Database.BeginTransactionAsync(cancellationToken);
            challenge.RevokedAt = now;
            challenge.Version = Guid.NewGuid();
            _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
            {
                Id = Guid.NewGuid(),
                RecoveryRequestId = request.Id,
                TargetUserId = request.RequestedUserId,
                Action = "PhoneProofExpired",
                Outcome = "Expired",
                OccurredAt = now,
                IpHash = ipHash,
                Details = "El desafío OTP venció sin consumirse."
            });

            try
            {
                await _db.SaveChangesAsync(cancellationToken);
                await expirationTransaction.CommitAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                await expirationTransaction.RollbackAsync(cancellationToken);
                _logger.LogWarning("A concurrent OTP expiration update was rejected.");
            }

            return Failure("El OTP expiró. Solicita al administrador que genere y envíe uno nuevo.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var verification = _passwordHasher.VerifyHashedPassword(
            request.RequestedUser,
            challenge.CodeHash,
            verificationCode);
        if (verification == PasswordVerificationResult.Failed)
        {
            challenge.FailedAttempts++;
            challenge.Version = Guid.NewGuid();
            if (challenge.FailedAttempts >= MaximumFailedAttempts)
            {
                challenge.RevokedAt = now;
            }

            _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
            {
                Id = Guid.NewGuid(),
                RecoveryRequestId = request.Id,
                TargetUserId = request.RequestedUserId,
                Action = "PhoneProofAttempt",
                Outcome = challenge.RevokedAt.HasValue ? "Locked" : "Invalid",
                OccurredAt = now,
                IpHash = ipHash,
                Details = $"Intento fallido {challenge.FailedAttempts} de {MaximumFailedAttempts}."
            });

            try
            {
                await _db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaction.RollbackAsync(cancellationToken);
                _logger.LogWarning("A concurrent phone-proof verification attempt was rejected.");
            }

            return Failure("El código no es válido, venció o la solicitud no está disponible.");
        }

        challenge.ConsumedAt = now;
        challenge.Version = Guid.NewGuid();
        request.RequestedUser.PhoneNumberConfirmed = true;
        request.RequestedUser.UpdatedAt = now;
        request.PhoneProofVerifiedAt = now;
        string? passwordResetAuthorization = null;
        DateTimeOffset? passwordResetAuthorizationExpiresAt = null;
        if (request.RequestKind == AccountRecoveryRequestKind.PasswordRecovery)
        {
            passwordResetAuthorization = await _userManager.GeneratePasswordResetTokenAsync(
                request.RequestedUser);
            request.PasswordResetAuthorizationHash =
                SecurityHash.Sha256(passwordResetAuthorization);
            passwordResetAuthorizationExpiresAt = now.AddMinutes(
                Math.Clamp(_options.PasswordResetAuthorizationLifetimeMinutes, 5, 60));
            request.PasswordResetAuthorizationExpiresAt = passwordResetAuthorizationExpiresAt;
            if (request.TokenExpiresAt < passwordResetAuthorizationExpiresAt)
            {
                request.TokenExpiresAt = passwordResetAuthorizationExpiresAt;
            }
        }
        request.UpdatedAt = now;
        request.Version = Guid.NewGuid();
        _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
        {
            Id = Guid.NewGuid(),
            RecoveryRequestId = request.Id,
            TargetUserId = request.RequestedUserId,
            Action = "PhoneProofAttempt",
            Outcome = "Verified",
            OccurredAt = now,
            IpHash = ipHash,
            Details = request.RequestKind == AccountRecoveryRequestKind.PasswordRecovery
                ? "OTP validado; teléfono confirmado y autorización temporal de restablecimiento emitida."
                : "Prueba de posesión del teléfono registrado completada; se confirmó el número."
        });

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogWarning("A concurrent phone-proof verification was rejected.");
            return Failure("El código no es válido, venció o la solicitud no está disponible.");
        }

        return new AccountRecoveryPhoneProofResult(
            true,
            PasswordResetAuthorization: passwordResetAuthorization,
            PasswordResetAuthorizationExpiresAt: passwordResetAuthorizationExpiresAt);
    }

    private static bool CanIssueForRequest(AccountRecoveryRequest request)
    {
        return request.RequestKind switch
        {
            AccountRecoveryRequestKind.PasswordRecovery =>
                request.Status == AccountRecoveryStatus.Approved,
            AccountRecoveryRequestKind.RecoveryCodeRenewal =>
                request.Status is AccountRecoveryStatus.Pending or AccountRecoveryStatus.ManualReview &&
                !request.PhoneProofVerifiedAt.HasValue,
            _ => false
        };
    }

    private static bool CanDeliverForRequest(AccountRecoveryRequest request)
    {
        return request.RequestKind switch
        {
            AccountRecoveryRequestKind.PasswordRecovery =>
                request.Status == AccountRecoveryStatus.Approved,
            AccountRecoveryRequestKind.RecoveryCodeRenewal =>
                request.Status is AccountRecoveryStatus.Pending or AccountRecoveryStatus.ManualReview &&
                !request.PhoneProofVerifiedAt.HasValue,
            _ => false
        };
    }

    private static bool CanVerifyForRequest(AccountRecoveryRequest request)
    {
        return request.RequestKind switch
        {
            AccountRecoveryRequestKind.PasswordRecovery =>
                request.Status == AccountRecoveryStatus.Approved,
            AccountRecoveryRequestKind.RecoveryCodeRenewal =>
                request.Status is AccountRecoveryStatus.Pending or AccountRecoveryStatus.ManualReview &&
                !request.PhoneProofVerifiedAt.HasValue,
            _ => false
        };
    }

    private static AccountRecoveryPhoneProofResult Failure(string message) =>
        new(false, message);
}
