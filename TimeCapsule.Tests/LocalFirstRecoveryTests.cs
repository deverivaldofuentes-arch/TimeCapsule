using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Services.Identity;
using TimeCapsule.Services.Security;

namespace TimeCapsule.Tests;

public sealed class LocalFirstRecoveryTests
{
    [Fact]
    public async Task RecoveryCodes_AreUniqueHashedAndRotationRevokesPreviousCodes()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var codeService = new RecoveryCodeService(
            db,
            scope.ServiceProvider.GetRequiredService<IPasswordHasher<ApplicationUser>>());
        var user = CreateUser();
        Assert.True((await userManager.CreateAsync(user, "Initial1!Password")).Succeeded);

        var firstCodes = await codeService.GenerateAsync(user);
        var storedCodes = await db.AccountRecoveryCodes
            .Where(code => code.UserId == user.Id)
            .ToListAsync();

        Assert.Equal(RecoveryCodeService.CodeCount, firstCodes.Count);
        Assert.Equal(firstCodes.Count, firstCodes.Distinct(StringComparer.Ordinal).Count());
        Assert.All(firstCodes, code => Assert.Equal(22, code.Length));
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<ApplicationUser>>();
        Assert.All(firstCodes, rawCode =>
        {
            Assert.Contains(storedCodes, stored =>
                passwordHasher.VerifyHashedPassword(user, stored.CodeHash, rawCode) !=
                PasswordVerificationResult.Failed);
        });

        var secondCodes = await codeService.GenerateAsync(user);
        Assert.Equal(RecoveryCodeService.CodeCount, secondCodes.Count);
        Assert.All(storedCodes, code => Assert.NotNull(code.RevokedAt));
        Assert.Equal(
            RecoveryCodeService.CodeCount,
            await db.AccountRecoveryCodes.CountAsync(code =>
                code.UserId == user.Id &&
                code.RevokedAt == null &&
                code.ConsumedAt == null));
        Assert.Null(await codeService.FindAvailableCodeAsync(user, firstCodes[0]));
        Assert.NotNull(await codeService.FindAvailableCodeAsync(user, secondCodes[0]));
    }

    [Fact]
    public async Task RecoveryRequest_IsGenericAndReservesMatchingCodeOnce()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var codeService = new RecoveryCodeService(
            db,
            scope.ServiceProvider.GetRequiredService<IPasswordHasher<ApplicationUser>>());
        var user = CreateUser();
        Assert.True((await userManager.CreateAsync(user, "Initial1!Password")).Succeeded);
        var codes = await codeService.GenerateAsync(user);
        var recoveryService = CreateRecoveryService(db, userManager, codeService);

        var invalid = await recoveryService.RequestAsync(
            user.Email!,
            "+59170000001",
            codes[0],
            IpHash("ip-hash"));
        var valid = await recoveryService.RequestAsync(
            user.Email!,
            user.PhoneNumber!,
            codes[0],
            IpHash("ip-hash"));
        var repeated = await recoveryService.RequestAsync(
            user.UserName!,
            user.PhoneNumber!,
            codes[0],
            IpHash("ip-hash"));

        Assert.True(invalid.Succeeded);
        Assert.True(valid.Succeeded);
        Assert.True(repeated.Succeeded);
        Assert.NotNull(invalid.RequestId);
        Assert.NotNull(invalid.ContinuationCredential);
        Assert.NotNull(valid.RequestId);
        Assert.NotNull(valid.ContinuationCredential);
        Assert.NotEqual(invalid.RequestId, valid.RequestId);
        Assert.Single(await db.AccountRecoveryRequests.ToListAsync());
        Assert.NotEqual(codes[0], (await db.AccountRecoveryRequests.SingleAsync()).TokenHash);
        Assert.Equal(user.Id, (await db.AccountRecoveryRequests.SingleAsync()).RequestedUserId);
        Assert.False(user.PhoneNumberConfirmed);
        Assert.False(user.EmailConfirmed);
        var savedRequest = await db.AccountRecoveryRequests.SingleAsync();
        Assert.NotNull(await db.AccountRecoveryCodes.SingleOrDefaultAsync(code =>
            code.ReservedByRequestId == savedRequest.Id));
    }

    [Fact]
    public async Task ManualReviewRequiresSecondAdminAndApprovedCredentialResetsPasswordOnce()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var codeService = new RecoveryCodeService(
            db,
            scope.ServiceProvider.GetRequiredService<IPasswordHasher<ApplicationUser>>());
        var user = CreateUser();
        Assert.True((await userManager.CreateAsync(user, "Initial1!Password")).Succeeded);
        var oldSecurityStamp = user.SecurityStamp;
        var codes = await codeService.GenerateAsync(user);
        var recoveryService = CreateRecoveryService(db, userManager, codeService);
        var request = await recoveryService.RequestAsync(
            user.UserName!,
            user.PhoneNumber!,
            codes[0],
            IpHash("ip-hash"));
        var requestId = request.RequestId!.Value;
        var continuationCredential = request.ContinuationCredential!;
        var firstAdminId = Guid.NewGuid();
        var secondAdminId = Guid.NewGuid();

        Assert.True((await recoveryService.MarkForManualReviewAsync(
            requestId,
            firstAdminId,
            "Requiere revisión adicional.")).Succeeded);
        Assert.False((await recoveryService.ApproveAsync(
            requestId,
            firstAdminId,
            "Mismo administrador.")).Succeeded);
        Assert.True((await recoveryService.ApproveAsync(
            requestId,
            secondAdminId,
            "Revisión independiente completada.")).Succeeded);

        var reset = await recoveryService.ResetPasswordAsync(
            requestId,
            continuationCredential,
            "Replacement2!Password",
            IpHash("ip-hash"));
        var repeatedReset = await recoveryService.ResetPasswordAsync(
            requestId,
            continuationCredential,
            "Another3!Password",
            IpHash("ip-hash"));

        Assert.True(reset.Succeeded);
        Assert.False(repeatedReset.Succeeded);
        Assert.True(await userManager.CheckPasswordAsync(user, "Replacement2!Password"));
        Assert.NotEqual(oldSecurityStamp, user.SecurityStamp);
        Assert.Equal(AccountRecoveryStatus.Used, (await db.AccountRecoveryRequests.SingleAsync()).Status);
        Assert.NotNull((await db.AccountRecoveryCodes.SingleAsync(code =>
            code.ReservedByRequestId == requestId)).ConsumedAt);
    }

    [Fact]
    public async Task RecoveryRequests_AreRateLimitedByAccountAliasesAndIp()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = CreateUser();
        Assert.True((await userManager.CreateAsync(user, "Initial1!Password")).Succeeded);
        var codeService = new RecoveryCodeService(
            db,
            scope.ServiceProvider.GetRequiredService<IPasswordHasher<ApplicationUser>>());
        var recoveryService = CreateRecoveryService(db, userManager, codeService);

        for (var index = 0; index < 5; index++)
        {
            await recoveryService.RequestAsync(
                user.Email!,
                user.PhoneNumber!,
                "incorrect-recovery-code",
                IpHash("account-ip"));
        }

        await recoveryService.RequestAsync(
            user.UserName!,
            user.PhoneNumber!,
            "incorrect-recovery-code",
            IpHash("account-ip"));
        var accountAttempts = await db.AccountRecoveryAttempts
            .Where(attempt => attempt.IpHash == IpHash("account-ip"))
            .ToListAsync();
        Assert.Equal(6, accountAttempts.Count);
        Assert.Single(accountAttempts, attempt => attempt.Outcome == "RateLimited");

        for (var index = 0; index < 15; index++)
        {
            await recoveryService.RequestAsync(
                $"unknown-user-{index}",
                "+59170000000",
                "incorrect-recovery-code",
                IpHash("shared-ip"));
        }

        await recoveryService.RequestAsync(
            "unknown-user-final",
            "+59170000000",
            "incorrect-recovery-code",
            IpHash("shared-ip"));
        var ipAttempts = await db.AccountRecoveryAttempts
            .Where(attempt => attempt.IpHash == IpHash("shared-ip"))
            .ToListAsync();
        Assert.Equal(16, ipAttempts.Count);
        Assert.Single(ipAttempts, attempt => attempt.Outcome == "RateLimited");
        Assert.Empty(await db.AccountRecoveryRequests.ToListAsync());
    }

    private static AccountRecoveryService CreateRecoveryService(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        RecoveryCodeService codeService) =>
        new(
            db,
            userManager,
            codeService,
            Options.Create(new AccountRecoveryOptions
            {
                ContinuationLifetimeMinutes = 60
            }),
            NullLogger<AccountRecoveryService>.Instance);

    private static string IpHash(string value) =>
        SecurityHash.Sha256(value);

    private static ApplicationUser CreateUser() =>
        new()
        {
            Id = Guid.NewGuid(),
            UserName = "local.user",
            Email = "local@example.test",
            DisplayName = "Local User",
            PhoneNumber = "+59170000000",
            TimeZoneId = "UTC",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

    private static ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase(Guid.NewGuid().ToString())
                .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();
        return services.BuildServiceProvider();
    }
}
