using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Services.Security;

namespace TimeCapsule.Services.Identity;

/// <summary>
/// Servicio de aplicación que implementa la lógica del dominio representado por AccountRecoveryService. Coordina consultas y persistencia mediante las dependencias inyectadas y prepara resultados para los controladores.
/// </summary>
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

    /// <summary>
    /// Ejecuta la operación AccountRecoveryService con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="db">Entrada utilizada por AccountRecoveryService.</param>
    /// <param name="userManager">Entrada utilizada por AccountRecoveryService.</param>
    /// <param name="recoveryCodeService">Entrada utilizada por AccountRecoveryService.</param>
    /// <param name="options">Entrada utilizada por AccountRecoveryService.</param>
    /// <param name="logger">Entrada utilizada por AccountRecoveryService.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    /// <summary>
    /// Ejecuta la operación AccountRecoveryService con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Persiste los cambios mediante Entity Framework Core al invocar SaveChangesAsync.
    /// </summary>
    /// <param name="db">Entrada utilizada por AccountRecoveryService.</param>
    /// <param name="userManager">Entrada utilizada por AccountRecoveryService.</param>
    /// <param name="recoveryCodeService">Entrada utilizada por AccountRecoveryService.</param>
    /// <param name="options">Entrada utilizada por AccountRecoveryService.</param>
    /// <param name="logger">Entrada utilizada por AccountRecoveryService.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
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

    /// <summary>
    /// Ejecuta la operación RequestAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Aplica cambios al conjunto de entidades y los persiste según el flujo de la implementación.
    /// </summary>
    /// <param name="identifier">Entrada utilizada por RequestAsync.</param>
    /// <param name="phoneNumber">Entrada utilizada por RequestAsync.</param>
    /// <param name="recoveryCode">Entrada utilizada por RequestAsync.</param>
    /// <param name="ipHash">Entrada utilizada por RequestAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por RequestAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    /// <summary>
    /// Ejecuta la operación RequestAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Persiste los cambios mediante Entity Framework Core al invocar SaveChangesAsync.
    /// </summary>
    /// <param name="identifier">Entrada utilizada por RequestAsync.</param>
    /// <param name="phoneNumber">Entrada utilizada por RequestAsync.</param>
    /// <param name="recoveryCode">Entrada utilizada por RequestAsync.</param>
    /// <param name="ipHash">Entrada utilizada por RequestAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por RequestAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<AccountRecoveryOperationResult> RequestAsync(
        string identifier,
        string phoneNumber,
        string recoveryCode,
        string ipHash,
        CancellationToken cancellationToken = default) =>
        await RequestCoreAsync(
            identifier,
            phoneNumber,
            recoveryCode,
            ipHash,
            AccountRecoveryRequestKind.PasswordRecovery,
            cancellationToken);

    /// <summary>
    /// Ejecuta la operación RequestCodeRenewalAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Persiste los cambios mediante Entity Framework Core al invocar SaveChangesAsync.
    /// </summary>
    /// <param name="identifier">Entrada utilizada por RequestCodeRenewalAsync.</param>
    /// <param name="phoneNumber">Entrada utilizada por RequestCodeRenewalAsync.</param>
    /// <param name="ipHash">Entrada utilizada por RequestCodeRenewalAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por RequestCodeRenewalAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<AccountRecoveryOperationResult> RequestCodeRenewalAsync(
        string identifier,
        string phoneNumber,
        string ipHash,
        CancellationToken cancellationToken = default) =>
        await RequestCoreAsync(
            identifier,
            phoneNumber,
            null,
            ipHash,
            AccountRecoveryRequestKind.RecoveryCodeRenewal,
            cancellationToken);

    private async Task<AccountRecoveryOperationResult> RequestCoreAsync(
        string identifier,
        string phoneNumber,
        string? recoveryCode,
        string ipHash,
        AccountRecoveryRequestKind requestKind,
        CancellationToken cancellationToken)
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

        var code = requestKind == AccountRecoveryRequestKind.PasswordRecovery
            ? await _recoveryCodeService.FindAvailableCodeAsync(
                user,
                recoveryCode?.Trim() ?? string.Empty,
                cancellationToken)
            : null;
        if (requestKind == AccountRecoveryRequestKind.PasswordRecovery && code is null)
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
            RequestKind = requestKind,
            Status = requestKind == AccountRecoveryRequestKind.RecoveryCodeRenewal
                ? AccountRecoveryStatus.ManualReview
                : AccountRecoveryStatus.Pending,
            RequestedAt = now,
            UpdatedAt = now,
            TokenHash = SecurityHash.Sha256(credential),
            TokenExpiresAt = now.AddMinutes(Math.Clamp(_options.ContinuationLifetimeMinutes, 5, 1440)),
            Version = Guid.NewGuid()
        };

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        if (code is not null)
        {
            code.ReservedByRequestId = request.Id;
            code.Version = Guid.NewGuid();
        }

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
            prior.PasswordResetAuthorizationHash = null;
            prior.PasswordResetAuthorizationExpiresAt = null;
            prior.UpdatedAt = now;
            prior.Version = Guid.NewGuid();
            await ReleaseReservationAsync(prior.Id, cancellationToken);
            await RevokeChallengesAsync(prior.Id, now, cancellationToken);
        }

        _db.AccountRecoveryRequests.Add(request);
        _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
        {
            Id = Guid.NewGuid(),
            RecoveryRequestId = request.Id,
            TargetUserId = user.Id,
            Action = "Created",
            Outcome = request.Status.ToString(),
            OccurredAt = now,
            Details = requestKind == AccountRecoveryRequestKind.PasswordRecovery
                ? "Solicitud local creada con código de recuperación."
                : "Solicitud de renovación de códigos enviada a revisión manual."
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
        catch (DbUpdateException exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogWarning(exception, "The recovery request could not be persisted.");
            return GenericSuccess();
        }

        return new AccountRecoveryOperationResult(
            true,
            RequestId: request.Id,
            ContinuationCredential: credential);
    }

    /// <summary>
    /// Ejecuta la operación ExpireExpiredRequestsAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Persiste los cambios mediante Entity Framework Core al invocar SaveChangesAsync.
    /// </summary>
    /// <param name="cancellationToken">Entrada utilizada por ExpireExpiredRequestsAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<int> ExpireExpiredRequestsAsync(
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var expiredRequests = await _db.AccountRecoveryRequests
            .Where(request =>
                (request.Status == AccountRecoveryStatus.Pending ||
                 request.Status == AccountRecoveryStatus.ManualReview ||
                 (request.Status == AccountRecoveryStatus.Approved &&
                  request.RequestKind == AccountRecoveryRequestKind.PasswordRecovery)) &&
                request.TokenExpiresAt.HasValue &&
                request.TokenExpiresAt <= now)
            .ToListAsync(cancellationToken);

        foreach (var request in expiredRequests)
        {
            request.Status = AccountRecoveryStatus.Expired;
            request.TokenHash = null;
            request.TokenExpiresAt = null;
            request.PasswordResetAuthorizationHash = null;
            request.PasswordResetAuthorizationExpiresAt = null;
            request.UpdatedAt = now;
            request.Version = Guid.NewGuid();
            await ReleaseReservationAsync(request.Id, cancellationToken);
            await RevokeChallengesAsync(request.Id, now, cancellationToken);
            _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
            {
                Id = Guid.NewGuid(),
                RecoveryRequestId = request.Id,
                TargetUserId = request.RequestedUserId,
                Action = "Expired",
                Outcome = "Expired",
                OccurredAt = now,
                Details = "La autorización de recuperación expiró antes de completarse."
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

    /// <summary>
    /// Ejecuta la operación ApproveAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="requestId">Entrada utilizada por ApproveAsync.</param>
    /// <param name="adminUserId">Entrada utilizada por ApproveAsync.</param>
    /// <param name="justification">Entrada utilizada por ApproveAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por ApproveAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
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

        if (request.RequestKind != AccountRecoveryRequestKind.PasswordRecovery)
        {
            return Failure("Esta solicitud no corresponde a un restablecimiento de contraseña.");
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

        if (request.RequestedUser is null ||
            string.IsNullOrWhiteSpace(request.RequestedUser.PhoneNumber))
        {
            return Failure("La cuenta no tiene un teléfono registrado para completar la verificación OTP.");
        }

        var reservedCode = await _db.AccountRecoveryCodes
            .SingleOrDefaultAsync(
                code => code.ReservedByRequestId == request.Id &&
                    code.ConsumedAt == null &&
                    code.RevokedAt == null,
                cancellationToken);
        if (reservedCode is null)
        {
            return Failure("La solicitud ya no tiene un código de recuperación disponible.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        request.Status = AccountRecoveryStatus.Approved;
        request.AssignedAdminUserId ??= adminUserId;
        request.ReviewedByAdminUserId = adminUserId;
        request.ApprovedAt = now;
        request.ReviewJustification = justification.Trim();
        request.TokenExpiresAt = now.AddMinutes(
            Math.Clamp(_options.ContinuationLifetimeMinutes, 5, 1440));
        request.PhoneProofVerifiedAt = null;
        request.PasswordResetAuthorizationHash = null;
        request.PasswordResetAuthorizationExpiresAt = null;
        request.WhatsAppDeliveryStatus = WhatsAppDeliveryStatus.Pending;
        request.WhatsAppSentAt = null;
        request.WhatsAppFailureCode = null;
        request.WhatsAppFailureMessage = null;
        request.UpdatedAt = now;
        request.Version = Guid.NewGuid();
        await RevokeChallengesAsync(request.Id, now, cancellationToken);
        _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
        {
            Id = Guid.NewGuid(),
            RecoveryRequestId = request.Id,
            TargetUserId = request.RequestedUserId,
            ActorUserId = adminUserId,
            Action = "Approved",
            Outcome = "AwaitingPhoneProof",
            OccurredAt = now,
            Details = "Solicitud aprobada administrativamente; pendiente de validar el OTP para restablecer la contraseña."
        });

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogWarning("A concurrent account recovery approval was rejected.");
            return Failure("La solicitud cambió durante la revisión. Recarga el detalle e inténtalo nuevamente.");
        }

        return new AccountRecoveryOperationResult(true, RequestId: request.Id);
    }

    /// <summary>
    /// Ejecuta la operación ApproveCodeRenewalAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="requestId">Entrada utilizada por ApproveCodeRenewalAsync.</param>
    /// <param name="adminUserId">Entrada utilizada por ApproveCodeRenewalAsync.</param>
    /// <param name="justification">Entrada utilizada por ApproveCodeRenewalAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por ApproveCodeRenewalAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<AccountRecoveryOperationResult> ApproveCodeRenewalAsync(
        Guid requestId,
        Guid adminUserId,
        string justification,
        CancellationToken cancellationToken = default)
    {
        var request = await _db.AccountRecoveryRequests
            .Include(item => item.RequestedUser)
            .SingleOrDefaultAsync(item => item.Id == requestId, cancellationToken);
        if (request?.RequestedUser is null ||
            request.RequestKind != AccountRecoveryRequestKind.RecoveryCodeRenewal)
        {
            return Failure("Solicitud de renovación no encontrada.");
        }

        if (request.RequestedUserId == adminUserId)
        {
            return Failure("Un administrador no puede resolver su propia solicitud.");
        }

        if (request.Status != AccountRecoveryStatus.ManualReview)
        {
            return Failure("La solicitud de renovación ya fue procesada.");
        }

        if (!request.AssignedAdminUserId.HasValue ||
            request.AssignedAdminUserId == adminUserId)
        {
            return Failure("La revisión manual requiere un segundo administrador distinto.");
        }

        if (!request.RequestedUser.PhoneNumberConfirmed ||
            request.PhoneProofVerifiedAt is null)
        {
            return Failure("La aprobación requiere una prueba válida del teléfono previamente confirmado.");
        }

        if (request.TokenExpiresAt is null || request.TokenExpiresAt <= DateTimeOffset.UtcNow)
        {
            await ExpireRequestAsync(request, DateTimeOffset.UtcNow, cancellationToken);
            return Failure("La solicitud venció; la persona debe iniciar una nueva solicitud.");
        }

        if (string.IsNullOrWhiteSpace(justification))
        {
            return Failure("Registra el motivo de la renovación.");
        }

        var now = DateTimeOffset.UtcNow;
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        request.Status = AccountRecoveryStatus.Approved;
        request.ReviewedByAdminUserId = adminUserId;
        request.ApprovedAt = now;
        request.ReviewJustification = justification.Trim();
        request.TokenHash = null;
        request.PasswordResetAuthorizationHash = null;
        request.PasswordResetAuthorizationExpiresAt = null;
        request.WhatsAppDeliveryStatus = WhatsAppDeliveryStatus.Pending;
        request.WhatsAppSentAt = null;
        request.WhatsAppFailureCode = null;
        request.WhatsAppFailureMessage = null;
        request.UpdatedAt = now;
        request.Version = Guid.NewGuid();

        IReadOnlyList<string> recoveryCodes;
        try
        {
            recoveryCodes = await _recoveryCodeService.GenerateAsync(
                request.RequestedUser,
                cancellationToken,
                request.Id);
            _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
            {
                Id = Guid.NewGuid(),
                RecoveryRequestId = request.Id,
                TargetUserId = request.RequestedUserId,
                ActorUserId = adminUserId,
                Action = "RecoveryCodesRenewedByAdmin",
                Outcome = "PendingManualDelivery",
                OccurredAt = now,
                Details = justification.Trim()
            });
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogWarning("A concurrent administrator recovery-code renewal was rejected.");
            return Failure("La solicitud cambió durante la revisión. Recarga el detalle e inténtalo nuevamente.");
        }

        return new AccountRecoveryOperationResult(
            true,
            RequestId: request.Id,
            RecoveryCodes: recoveryCodes);
    }

    /// <summary>
    /// Ejecuta la operación MarkSecretDeliveredAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Aplica cambios al conjunto de entidades y los persiste según el flujo de la implementación.
    /// </summary>
    /// <param name="requestId">Entrada utilizada por MarkSecretDeliveredAsync.</param>
    /// <param name="adminUserId">Entrada utilizada por MarkSecretDeliveredAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por MarkSecretDeliveredAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<AccountRecoveryOperationResult> MarkSecretDeliveredAsync(
        Guid requestId,
        Guid adminUserId,
        CancellationToken cancellationToken = default)
    {
        var request = await _db.AccountRecoveryRequests
            .Include(item => item.RequestedUser)
            .SingleOrDefaultAsync(item => item.Id == requestId, cancellationToken);
        if (request?.RequestedUser is null ||
            request.RequestKind != AccountRecoveryRequestKind.RecoveryCodeRenewal ||
            request.Status != AccountRecoveryStatus.Approved ||
            request.ReviewedByAdminUserId != adminUserId ||
            !request.RequestedUser.PhoneNumberConfirmed ||
            request.WhatsAppDeliveryStatus != WhatsAppDeliveryStatus.Pending ||
            request.WhatsAppSentAt.HasValue)
        {
            return Failure("No se puede registrar la entrega de esta solicitud.");
        }

        var now = DateTimeOffset.UtcNow;
        request.WhatsAppDeliveryStatus = WhatsAppDeliveryStatus.Sent;
        request.WhatsAppSentAt = now;
        request.UpdatedAt = now;
        request.Version = Guid.NewGuid();
        _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
        {
            Id = Guid.NewGuid(),
            RecoveryRequestId = request.Id,
            TargetUserId = request.RequestedUserId,
            ActorUserId = adminUserId,
            Action = "RecoveryCodesDelivered",
            Outcome = "ManualWhatsApp",
            OccurredAt = now,
            Details = "El administrador confirmó el envío manual al teléfono confirmado de la cuenta."
        });

        if (!await SaveWithConcurrencyHandlingAsync(cancellationToken))
        {
            return Failure("La solicitud cambió durante la operación. Recarga e inténtalo nuevamente.");
        }

        return new AccountRecoveryOperationResult(true, RequestId: request.Id);
    }

    /// <summary>
    /// Ejecuta la operación GetPasswordResetContextAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="authorization">Entrada utilizada por GetPasswordResetContextAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetPasswordResetContextAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<AccountRecoveryPasswordResetContext?> GetPasswordResetContextAsync(
        string authorization,
        CancellationToken cancellationToken = default)
    {
        var request = await FindPasswordResetRequestAsync(
            authorization,
            cancellationToken);
        if (request is null)
        {
            return null;
        }

        return new AccountRecoveryPasswordResetContext(
            request.RequestedUser!.Email ?? request.RequestedUser.UserName ?? string.Empty,
            request.PasswordResetAuthorizationExpiresAt!.Value);
    }

    /// <summary>
    /// Ejecuta la operación ResetPasswordAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="authorization">Entrada utilizada por ResetPasswordAsync.</param>
    /// <param name="newPassword">Entrada utilizada por ResetPasswordAsync.</param>
    /// <param name="ipHash">Entrada utilizada por ResetPasswordAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por ResetPasswordAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<AccountRecoveryOperationResult> ResetPasswordAsync(
        string authorization,
        string newPassword,
        string ipHash,
        CancellationToken cancellationToken = default)
    {
        var request = await FindPasswordResetRequestAsync(
            authorization,
            cancellationToken);
        if (request is null)
        {
            return Failure("La autorización de restablecimiento no es válida o expiró.");
        }

        var user = request.RequestedUser!;
        var recoveryCode = await _db.AccountRecoveryCodes
            .SingleOrDefaultAsync(code =>
                code.ReservedByRequestId == request.Id &&
                code.ConsumedAt == null &&
                code.RevokedAt == null,
                cancellationToken);
        if (recoveryCode is null)
        {
            return Failure("El código de recuperación ya no está disponible.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var resetResult = await _userManager.ResetPasswordAsync(
            user,
            authorization,
            newPassword);
        if (!resetResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new AccountRecoveryOperationResult(
                false,
                IdentityErrors: resetResult.Errors.ToArray());
        }

        var stampResult = await _userManager.UpdateSecurityStampAsync(user);
        if (!stampResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new AccountRecoveryOperationResult(
                false,
                IdentityErrors: stampResult.Errors.ToArray());
        }

        var now = DateTimeOffset.UtcNow;
        recoveryCode.ConsumedAt = now;
        recoveryCode.Version = Guid.NewGuid();
        user.UpdatedAt = now;
        request.Status = AccountRecoveryStatus.Used;
        request.TokenUsedAt = now;
        request.TokenHash = null;
        request.TokenExpiresAt = null;
        request.PasswordResetAuthorizationHash = null;
        request.PasswordResetAuthorizationExpiresAt = null;
        request.UpdatedAt = now;
        request.Version = Guid.NewGuid();
        _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
        {
            Id = Guid.NewGuid(),
            RecoveryRequestId = request.Id,
            TargetUserId = user.Id,
            Action = "PasswordResetCompleted",
            Outcome = "Success",
            OccurredAt = now,
            IpHash = ipHash,
            Details = "La contraseña se restableció mediante Identity tras la aprobación y validación OTP."
        });

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogWarning("A concurrent account password reset was rejected.");
            return Failure("La solicitud cambió durante el restablecimiento. Inicia una nueva solicitud.");
        }

        return new AccountRecoveryOperationResult(
            true,
            RequestId: request.Id,
            Email: user.Email);
    }

    /// <summary>
    /// Ejecuta la operación MarkForManualReviewAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Aplica cambios al conjunto de entidades y los persiste según el flujo de la implementación.
    /// </summary>
    /// <param name="requestId">Entrada utilizada por MarkForManualReviewAsync.</param>
    /// <param name="adminUserId">Entrada utilizada por MarkForManualReviewAsync.</param>
    /// <param name="justification">Entrada utilizada por MarkForManualReviewAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por MarkForManualReviewAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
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

    /// <summary>
    /// Ejecuta la operación RejectAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Aplica cambios al conjunto de entidades y los persiste según el flujo de la implementación.
    /// </summary>
    /// <param name="requestId">Entrada utilizada por RejectAsync.</param>
    /// <param name="adminUserId">Entrada utilizada por RejectAsync.</param>
    /// <param name="reason">Entrada utilizada por RejectAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por RejectAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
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

        if (request.Status == AccountRecoveryStatus.ManualReview &&
            request.AssignedAdminUserId == adminUserId)
        {
            return Failure("La verificación manual requiere un segundo administrador.");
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
        request.PasswordResetAuthorizationHash = null;
        request.PasswordResetAuthorizationExpiresAt = null;
        request.UpdatedAt = now;
        request.Version = Guid.NewGuid();
        await ReleaseReservationAsync(request.Id, cancellationToken);
        await RevokeChallengesAsync(request.Id, now, cancellationToken);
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

    private async Task RevokeChallengesAsync(
        Guid requestId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var challenges = await _db.AccountRecoveryVerificationChallenges
            .Where(challenge =>
                challenge.RecoveryRequestId == requestId &&
                challenge.ConsumedAt == null &&
                challenge.RevokedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var challenge in challenges)
        {
            challenge.RevokedAt = now;
            challenge.Version = Guid.NewGuid();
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
        request.PasswordResetAuthorizationHash = null;
        request.PasswordResetAuthorizationExpiresAt = null;
        request.UpdatedAt = now;
        request.Version = Guid.NewGuid();
        await ReleaseReservationAsync(request.Id, cancellationToken);
        await RevokeChallengesAsync(request.Id, now, cancellationToken);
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

    private async Task<AccountRecoveryRequest?> FindPasswordResetRequestAsync(
        string authorization,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(authorization))
        {
            return null;
        }

        var authorizationHash = SecurityHash.Sha256(authorization);
        var request = await _db.AccountRecoveryRequests
            .Include(item => item.RequestedUser)
            .SingleOrDefaultAsync(
                item => item.PasswordResetAuthorizationHash == authorizationHash,
                cancellationToken);
        if (request?.RequestedUser is null ||
            request.RequestKind != AccountRecoveryRequestKind.PasswordRecovery ||
            request.Status != AccountRecoveryStatus.Approved ||
            !request.PhoneProofVerifiedAt.HasValue ||
            !request.RequestedUser.PhoneNumberConfirmed ||
            request.TokenUsedAt.HasValue ||
            request.PasswordResetAuthorizationExpiresAt <= DateTimeOffset.UtcNow ||
            !SecurityHash.MatchesSha256(
                request.PasswordResetAuthorizationHash,
                authorization))
        {
            return null;
        }

        var hasReservedCode = await _db.AccountRecoveryCodes.AnyAsync(code =>
            code.ReservedByRequestId == request.Id &&
            code.ConsumedAt == null &&
            code.RevokedAt == null,
            cancellationToken);
        if (!hasReservedCode)
        {
            return null;
        }

        return request;
    }

    private static AccountRecoveryOperationResult GenericSuccess() =>
        new(
            true,
            RequestId: Guid.NewGuid(),
            ContinuationCredential: CreateCredential());

    private static AccountRecoveryOperationResult Failure(string message) =>
        new(false, message);
}
