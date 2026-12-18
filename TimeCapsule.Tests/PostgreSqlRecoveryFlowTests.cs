using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Services.Identity;
using TimeCapsule.Services.Security;

namespace TimeCapsule.Tests;

public sealed class PostgreSqlRecoveryFlowTests
{
    [PostgreSqlFact]
    public async Task RegistrationCodes_CanCompleteApprovedOtpPasswordReset()
    {
        var targetUserId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();
        var secondAdminUserId = Guid.NewGuid();
        var ipHash = SecurityHash.Sha256(Guid.NewGuid().ToString("N"));

        using var configurationDb = new TimeCapsuleDbContextFactory().CreateDbContext([]);
        var connectionString = configurationDb.Database.GetConnectionString()
            ?? throw new InvalidOperationException("The PostgreSQL test connection is not configured.");

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString));
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        using var provider = services.BuildServiceProvider();
        try
        {
            using var scope = provider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var passwordHasher = scope.ServiceProvider
                .GetRequiredService<IPasswordHasher<ApplicationUser>>();
            var user = CreateUser(targetUserId, "recovery-user");
            user.PhoneNumberConfirmed = false;
            var admin = CreateUser(adminUserId, "recovery-admin");
            var secondAdmin = CreateUser(secondAdminUserId, "recovery-reviewer");

            Assert.True((await userManager.CreateAsync(user, "Initial1!Password")).Succeeded);
            Assert.True((await userManager.CreateAsync(admin, "Initial2!Password")).Succeeded);
            Assert.True((await userManager.CreateAsync(secondAdmin, "Initial3!Password")).Succeeded);

            var codeService = new RecoveryCodeService(db, passwordHasher);
            var issuedCodes = await codeService.GenerateAsync(user);
            Assert.Equal(RecoveryCodeService.CodeCount, issuedCodes.Count);

            var storedCodes = await db.AccountRecoveryCodes
                .Where(code => code.UserId == targetUserId)
                .ToListAsync();
            Assert.Equal(RecoveryCodeService.CodeCount, storedCodes.Count);
            Assert.All(issuedCodes, rawCode =>
                Assert.Contains(storedCodes, stored =>
                    passwordHasher.VerifyHashedPassword(user, stored.CodeHash, rawCode) !=
                    PasswordVerificationResult.Failed));

            var recoveryService = new AccountRecoveryService(
                db,
                userManager,
                codeService,
                Options.Create(new AccountRecoveryOptions
                {
                    ContinuationLifetimeMinutes = 60
                }),
                NullLogger<AccountRecoveryService>.Instance);
            var phoneProofService = new AccountRecoveryPhoneProofService(
                db,
                userManager,
                passwordHasher,
                Options.Create(new AccountRecoveryOptions()),
                NullLogger<AccountRecoveryPhoneProofService>.Instance);

            var requestResult = await recoveryService.RequestAsync(
                user.Email!,
                user.PhoneNumber!,
                issuedCodes[0],
                ipHash);

            Assert.True(requestResult.Succeeded);
            Assert.NotNull(requestResult.RequestId);
            Assert.NotNull(requestResult.ContinuationCredential);

            var request = await db.AccountRecoveryRequests
                .SingleAsync(item => item.Id == requestResult.RequestId);
            Assert.Equal(AccountRecoveryStatus.Pending, request.Status);
            Assert.Equal(
                SecurityHash.Sha256(requestResult.ContinuationCredential),
                request.TokenHash);
            Assert.NotNull(await db.AccountRecoveryCodes.SingleOrDefaultAsync(code =>
                code.UserId == targetUserId &&
                code.ReservedByRequestId == request.Id));

            Assert.True((await recoveryService.MarkForManualReviewAsync(
                request.Id,
                admin.Id,
                "Verificación separada requerida en fixture PostgreSQL.")).Succeeded);
            var approval = await recoveryService.ApproveAsync(
                request.Id,
                secondAdmin.Id,
                "Identidad revisada en fixture PostgreSQL.");
            Assert.True(approval.Succeeded);

            var challenge = await phoneProofService.IssueAsync(request.Id, admin.Id);
            Assert.True(challenge.Succeeded);
            Assert.NotNull(challenge.VerificationCode);
            Assert.NotNull(challenge.ChallengeId);
            Assert.False((await phoneProofService.IssueAsync(request.Id, admin.Id)).Succeeded);
            Assert.True((await phoneProofService.MarkDeliveredAsync(
                request.Id,
                challenge.ChallengeId.Value,
                admin.Id)).Succeeded);
            var verification = await phoneProofService.VerifyAsync(
                request.Id,
                requestResult.ContinuationCredential!,
                challenge.VerificationCode,
                ipHash);
            Assert.True(verification.Succeeded);
            Assert.True(user.PhoneNumberConfirmed);
            Assert.NotNull(verification.PasswordResetAuthorization);
            Assert.True(verification.PasswordResetAuthorizationExpiresAt > DateTimeOffset.UtcNow);
            Assert.Equal(
                SecurityHash.Sha256(verification.PasswordResetAuthorization!),
                request.PasswordResetAuthorizationHash);

            const string newPassword = "Permanent4!Password";
            var reset = await recoveryService.ResetPasswordAsync(
                verification.PasswordResetAuthorization!,
                newPassword,
                ipHash);
            Assert.True(reset.Succeeded);
            Assert.Equal(user.Email, reset.Email);
            Assert.True(await userManager.CheckPasswordAsync(user, newPassword));
            Assert.False(await userManager.CheckPasswordAsync(user, "Initial1!Password"));

            var completedRequest = await db.AccountRecoveryRequests
                .SingleAsync(item => item.Id == request.Id);
            Assert.Equal(AccountRecoveryStatus.Used, completedRequest.Status);
            Assert.Null(completedRequest.TokenHash);
            Assert.Null(completedRequest.PasswordResetAuthorizationHash);
            Assert.NotNull(await db.AccountRecoveryCodes.SingleOrDefaultAsync(code =>
                code.UserId == targetUserId &&
                code.ReservedByRequestId == request.Id &&
                code.ConsumedAt != null));
            var auditActions = await db.AccountRecoveryAuditEvents
                .Where(item => item.RecoveryRequestId == request.Id)
                .Select(item => item.Action)
                .ToListAsync();
            Assert.Contains("PasswordResetCompleted", auditActions);
            Assert.False((await recoveryService.ResetPasswordAsync(
                verification.PasswordResetAuthorization!,
                "Another4!Password",
                ipHash)).Succeeded);
            Assert.False((await phoneProofService.VerifyAsync(
                request.Id,
                requestResult.ContinuationCredential!,
                challenge.VerificationCode!,
                ipHash)).Succeeded);
        }
        finally
        {
            await CleanupAsync(targetUserId, adminUserId, secondAdminUserId, ipHash);
        }
    }

    private static ApplicationUser CreateUser(Guid id, string name)
    {
        var email = $"{name}-{id:N}@example.test";
        var now = DateTimeOffset.UtcNow;
        return new ApplicationUser
        {
            Id = id,
            UserName = email,
            Email = email,
            DisplayName = name,
            PhoneNumber = "+59170000000",
            PhoneNumberConfirmed = true,
            TimeZoneId = "UTC",
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    private static async Task CleanupAsync(
        Guid targetUserId,
        Guid adminUserId,
        Guid secondAdminUserId,
        string ipHash)
    {
        await using var db = new TimeCapsuleDbContextFactory().CreateDbContext([]);
        await db.AccountRecoveryAuditEvents
            .Where(item =>
                item.TargetUserId == targetUserId ||
                item.ActorUserId == targetUserId ||
                item.ActorUserId == adminUserId ||
                item.ActorUserId == secondAdminUserId)
            .ExecuteDeleteAsync();
        await db.AccountRecoveryCodes
            .Where(item => item.UserId == targetUserId)
            .ExecuteDeleteAsync();
        await db.AccountRecoveryRequests
            .Where(item => item.RequestedUserId == targetUserId)
            .ExecuteDeleteAsync();
        await db.AccountRecoveryAttempts
            .Where(item => item.IpHash == ipHash)
            .ExecuteDeleteAsync();
        await db.Users
            .Where(item =>
                item.Id == targetUserId ||
                item.Id == adminUserId ||
                item.Id == secondAdminUserId)
            .ExecuteDeleteAsync();
    }
}
