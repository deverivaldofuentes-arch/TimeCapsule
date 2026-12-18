using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Services.Identity;

/// <summary>
/// Servicio de aplicación que implementa la lógica del dominio representado por RecoveryCodeService. Coordina consultas y persistencia mediante las dependencias inyectadas y prepara resultados para los controladores.
/// </summary>
public sealed class RecoveryCodeService
{
    public const int CodeCount = 10;

    private readonly ApplicationDbContext _db;
    private readonly IPasswordHasher<ApplicationUser> _passwordHasher;

    /// <summary>
    /// Ejecuta la operación RecoveryCodeService con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Aplica cambios al conjunto de entidades y los persiste según el flujo de la implementación.
    /// </summary>
    /// <param name="db">Entrada utilizada por RecoveryCodeService.</param>
    /// <param name="passwordHasher">Entrada utilizada por RecoveryCodeService.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public RecoveryCodeService(
        ApplicationDbContext db,
        IPasswordHasher<ApplicationUser> passwordHasher)
    {
        _db = db;
        _passwordHasher = passwordHasher;
    }

    /// <summary>
    /// Ejecuta la operación GenerateAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Aplica cambios al conjunto de entidades y los persiste según el flujo de la implementación.
    /// </summary>
    /// <param name="user">Entrada utilizada por GenerateAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GenerateAsync.</param>
    /// <param name="null">Entrada utilizada por GenerateAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IReadOnlyList<string>> GenerateAsync(
        ApplicationUser user,
        CancellationToken cancellationToken = default,
        Guid? exceptRequestId = null)
    {
        var now = DateTimeOffset.UtcNow;
        var activeCodes = await _db.AccountRecoveryCodes
            .Where(code =>
                code.UserId == user.Id &&
                code.RevokedAt == null &&
                code.ConsumedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var code in activeCodes)
        {
            code.RevokedAt = now;
            code.ReservedByRequestId = null;
            code.Version = Guid.NewGuid();
        }

        var openRequests = await _db.AccountRecoveryRequests
            .Where(request =>
                request.RequestedUserId == user.Id &&
                (!exceptRequestId.HasValue || request.Id != exceptRequestId.Value) &&
                (request.Status == AccountRecoveryStatus.Pending ||
                 request.Status == AccountRecoveryStatus.Approved ||
                 request.Status == AccountRecoveryStatus.ManualReview))
            .ToListAsync(cancellationToken);

        foreach (var request in openRequests)
        {
            request.Status = AccountRecoveryStatus.Cancelled;
            request.TokenHash = null;
            request.TokenExpiresAt = null;
            request.UpdatedAt = now;
            request.Version = Guid.NewGuid();
            _db.AccountRecoveryAuditEvents.Add(new AccountRecoveryAuditEvent
            {
                Id = Guid.NewGuid(),
                RecoveryRequestId = request.Id,
                TargetUserId = user.Id,
                ActorUserId = user.Id,
                Action = "CancelledByCodeRotation",
                Outcome = "Cancelled",
                OccurredAt = now,
                Details = "Solicitud invalidada al rotar los códigos de recuperación."
            });
        }

        if (openRequests.Count > 0)
        {
            var requestIds = openRequests.Select(request => request.Id).ToArray();
            var challenges = await _db.AccountRecoveryVerificationChallenges
                .Where(challenge =>
                    requestIds.Contains(challenge.RecoveryRequestId) &&
                    challenge.ConsumedAt == null &&
                    challenge.RevokedAt == null)
                .ToListAsync(cancellationToken);
            foreach (var challenge in challenges)
            {
                challenge.RevokedAt = now;
                challenge.Version = Guid.NewGuid();
            }
        }

        var rawCodes = new HashSet<string>(StringComparer.Ordinal);
        while (rawCodes.Count < CodeCount)
        {
            rawCodes.Add(WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(16)));
        }

        foreach (var rawCode in rawCodes)
        {
            _db.AccountRecoveryCodes.Add(new AccountRecoveryCode
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                CodeHash = _passwordHasher.HashPassword(user, rawCode),
                CreatedAt = now
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        return rawCodes.ToArray();
    }

    /// <summary>
    /// Ejecuta la operación FindAvailableCodeAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="user">Entrada utilizada por FindAvailableCodeAsync.</param>
    /// <param name="rawCode">Entrada utilizada por FindAvailableCodeAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por FindAvailableCodeAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<AccountRecoveryCode?> FindAvailableCodeAsync(
        ApplicationUser user,
        string rawCode,
        CancellationToken cancellationToken = default)
    {
        var codes = await _db.AccountRecoveryCodes
            .Where(code =>
                code.UserId == user.Id &&
                code.ReservedByRequestId == null &&
                code.ConsumedAt == null &&
                code.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var code in codes)
        {
            if (_passwordHasher.VerifyHashedPassword(user, code.CodeHash, rawCode) !=
                PasswordVerificationResult.Failed)
            {
                return code;
            }
        }

        return null;
    }
}
