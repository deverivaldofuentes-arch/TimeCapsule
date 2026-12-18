using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Services.Identity;

public sealed class RecoveryCodeService
{
    public const int CodeCount = 10;

    private readonly ApplicationDbContext _db;
    private readonly IPasswordHasher<ApplicationUser> _passwordHasher;

    public RecoveryCodeService(
        ApplicationDbContext db,
        IPasswordHasher<ApplicationUser> passwordHasher)
    {
        _db = db;
        _passwordHasher = passwordHasher;
    }

    public async Task<IReadOnlyList<string>> GenerateAsync(
        ApplicationUser user,
        CancellationToken cancellationToken = default)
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
