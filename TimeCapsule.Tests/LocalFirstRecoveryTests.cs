using System.ComponentModel.DataAnnotations;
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
using TimeCapsule.Models.ViewModels.Account;
using TimeCapsule.Services.Identity;
using TimeCapsule.Services.Security;

namespace TimeCapsule.Tests;

public sealed class LocalFirstRecoveryTests
{
    [Fact]
    public void RecoveryPasswordResetViewModel_RejectsMismatchedPasswords()
    {
        var model = new RecoveryPasswordResetViewModel
        {
            NewPassword = "First4!Password",
            ConfirmPassword = "Second4!Password"
        };
        var validationResults = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            model,
            new ValidationContext(model),
            validationResults,
            validateAllProperties: true);

        Assert.False(isValid);
        Assert.Contains(validationResults, result =>
            result.MemberNames.Contains(nameof(model.ConfirmPassword)));
    }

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
        Assert.DoesNotContain(await db.AccountRecoveryRequests.ToListAsync(), saved =>
            saved.Id == invalid.RequestId ||
            saved.TokenHash == SecurityHash.Sha256(invalid.ContinuationCredential!));
        Assert.NotEqual(codes[0], (await db.AccountRecoveryRequests.SingleAsync()).TokenHash);
        Assert.Equal(user.Id, (await db.AccountRecoveryRequests.SingleAsync()).RequestedUserId);
        Assert.True(user.PhoneNumberConfirmed);
        Assert.False(user.EmailConfirmed);
        var savedRequest = await db.AccountRecoveryRequests.SingleAsync();
        Assert.NotNull(await db.AccountRecoveryCodes.SingleOrDefaultAsync(code =>
            code.ReservedByRequestId == savedRequest.Id));
    }

    [Fact]
    public async Task ApprovedRecoveryOtpAllowsOneTimePasswordResetWithoutTemporaryPassword()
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
        var phoneProofService = CreatePhoneProofService(
            db,
            userManager,
            scope.ServiceProvider.GetRequiredService<IPasswordHasher<ApplicationUser>>());
        var request = await recoveryService.RequestAsync(
            user.UserName!,
            user.PhoneNumber!,
            codes[0],
            IpHash("ip-hash"));
        var requestId = request.RequestId!.Value;
        var continuationCredential = request.ContinuationCredential!;
        var firstAdminId = Guid.NewGuid();
        var secondAdminId = Guid.NewGuid();
        var firstAdmin = CreateAdmin(firstAdminId, "first.admin", "first.admin@example.test");
        var secondAdmin = CreateAdmin(secondAdminId, "second.admin", "second.admin@example.test");
        Assert.True((await userManager.CreateAsync(firstAdmin, "Admin1!Password")).Succeeded);
        Assert.True((await userManager.CreateAsync(secondAdmin, "Admin2!Password")).Succeeded);

        Assert.True((await recoveryService.MarkForManualReviewAsync(
            requestId,
            firstAdminId,
            "Requiere revisión adicional.")).Succeeded);
        Assert.False((await recoveryService.RejectAsync(
            requestId,
            firstAdminId,
            "Mismo revisor no puede cerrar la revisión manual.")).Succeeded);
        Assert.False((await recoveryService.ApproveAsync(
            requestId,
            firstAdminId,
            "Mismo administrador.")).Succeeded);

        var approval = await recoveryService.ApproveAsync(
            requestId,
            secondAdminId,
            "Revisión independiente completada.");
        Assert.True(approval.Succeeded);
        var approvedRequest = await db.AccountRecoveryRequests.SingleAsync();
        Assert.Equal(AccountRecoveryStatus.Approved, approvedRequest.Status);
        Assert.Null(approvedRequest.PasswordResetAuthorizationHash);
        Assert.Null(approvedRequest.PhoneProofVerifiedAt);

        var challenge = await phoneProofService.IssueAsync(requestId, firstAdminId);
        Assert.True(challenge.Succeeded);
        Assert.NotNull(challenge.VerificationCode);
        Assert.NotNull(challenge.ChallengeId);
        Assert.True((await phoneProofService.MarkDeliveredAsync(
            requestId,
            challenge.ChallengeId.Value,
            firstAdminId)).Succeeded);
        var invalidCode = ((int.Parse(challenge.VerificationCode) + 1) % 100_000_000)
            .ToString("D8");
        Assert.False((await phoneProofService.VerifyAsync(
            requestId,
            continuationCredential,
            invalidCode,
            IpHash("ip-hash"))).Succeeded);

        var verification = await phoneProofService.VerifyAsync(
            requestId,
            continuationCredential,
            challenge.VerificationCode,
            IpHash("ip-hash"));
        Assert.True(verification.Succeeded);
        Assert.NotNull(verification.PasswordResetAuthorization);
        Assert.NotNull(verification.PasswordResetAuthorizationExpiresAt);
        Assert.NotNull(await recoveryService.GetPasswordResetContextAsync(
            verification.PasswordResetAuthorization!));
        Assert.False((await phoneProofService.VerifyAsync(
            requestId,
            continuationCredential,
            challenge.VerificationCode,
            IpHash("ip-hash"))).Succeeded);

        var invalidPassword = await recoveryService.ResetPasswordAsync(
            verification.PasswordResetAuthorization!,
            "short",
            IpHash("ip-hash"));
        Assert.False(invalidPassword.Succeeded);
        Assert.NotEmpty(invalidPassword.IdentityErrors!);

        const string newPassword = "New4!Password";
        var reset = await recoveryService.ResetPasswordAsync(
            verification.PasswordResetAuthorization!,
            newPassword,
            IpHash("ip-hash"));
        Assert.True(reset.Succeeded);
        Assert.Equal(user.Email, reset.Email);
        Assert.True(await userManager.CheckPasswordAsync(user, newPassword));
        Assert.False(await userManager.CheckPasswordAsync(user, "Initial1!Password"));
        Assert.False(user.RequiresPasswordChange);
        Assert.Null(user.TemporaryPasswordExpiresAt);
        Assert.Equal(AccountRecoveryStatus.Used, approvedRequest.Status);
        Assert.NotNull(approvedRequest.TokenUsedAt);
        Assert.Null(approvedRequest.TokenHash);
        Assert.Null(approvedRequest.PasswordResetAuthorizationHash);
        Assert.NotNull((await db.AccountRecoveryCodes.SingleAsync(code =>
            code.ReservedByRequestId == requestId)).ConsumedAt);
        Assert.NotNull((await db.AccountRecoveryVerificationChallenges.SingleAsync()).ConsumedAt);
        Assert.False((await recoveryService.ResetPasswordAsync(
            verification.PasswordResetAuthorization!,
            "New5!Password",
            IpHash("ip-hash"))).Succeeded);
        Assert.NotEqual(oldSecurityStamp, user.SecurityStamp);
        Assert.Contains(
            "PasswordResetCompleted",
            await db.AccountRecoveryAuditEvents
                .Where(item => item.RecoveryRequestId == requestId)
                .Select(item => item.Action)
                .ToListAsync());
    }

    [Fact]
    public async Task ExpiredOtpAndExpiredPasswordResetAuthorizationAreRejected()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<ApplicationUser>>();
        var user = CreateUser();
        Assert.True((await userManager.CreateAsync(user, "Initial1!Password")).Succeeded);
        var codeService = new RecoveryCodeService(db, passwordHasher);
        var codes = await codeService.GenerateAsync(user);
        var recoveryService = CreateRecoveryService(db, userManager, codeService);
        var request = await recoveryService.RequestAsync(
            user.Email!,
            user.PhoneNumber!,
            codes[0],
            IpHash("expired-proof"));
        var requestId = request.RequestId!.Value;
        var adminId = Guid.NewGuid();
        Assert.True((await userManager.CreateAsync(
            CreateAdmin(adminId, "expired-proof.admin", "expired-proof.admin@example.test"),
            "Admin1!Password")).Succeeded);
        Assert.True((await recoveryService.ApproveAsync(
            requestId,
            adminId,
            "Solicitud aprobada para validar expiraciones.")).Succeeded);
        var phoneProofService = CreatePhoneProofService(db, userManager, passwordHasher);
        var firstChallenge = await phoneProofService.IssueAsync(requestId, adminId);
        Assert.True(firstChallenge.Succeeded);
        Assert.True((await phoneProofService.MarkDeliveredAsync(
            requestId,
            firstChallenge.ChallengeId!.Value,
            adminId)).Succeeded);

        var expiredChallenge = await db.AccountRecoveryVerificationChallenges
            .SingleAsync(item => item.Id == firstChallenge.ChallengeId);
        expiredChallenge.CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-20);
        expiredChallenge.ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();

        var expiredOtpResult = await phoneProofService.VerifyAsync(
            requestId,
            request.ContinuationCredential!,
            firstChallenge.VerificationCode!,
            IpHash("expired-proof"));
        Assert.False(expiredOtpResult.Succeeded);
        Assert.Contains("OTP expiró", expiredOtpResult.ErrorMessage);
        Assert.NotNull(expiredChallenge.RevokedAt);

        var replacementChallenge = await phoneProofService.IssueAsync(requestId, adminId);
        Assert.True(replacementChallenge.Succeeded);
        Assert.True((await phoneProofService.MarkDeliveredAsync(
            requestId,
            replacementChallenge.ChallengeId!.Value,
            adminId)).Succeeded);
        var verified = await phoneProofService.VerifyAsync(
            requestId,
            request.ContinuationCredential!,
            replacementChallenge.VerificationCode!,
            IpHash("expired-proof"));
        Assert.True(verified.Succeeded);

        var savedRequest = await db.AccountRecoveryRequests.SingleAsync(item => item.Id == requestId);
        savedRequest.PasswordResetAuthorizationExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();
        Assert.Null(await recoveryService.GetPasswordResetContextAsync(
            verified.PasswordResetAuthorization!));
        Assert.False((await recoveryService.ResetPasswordAsync(
            verified.PasswordResetAuthorization!,
            "New4!Password",
            IpHash("expired-proof"))).Succeeded);
    }

    [Fact]
    public async Task CodeRenewalRequiresPhoneProofAndTwoAdminsThenReturnsTenNewCodesOnce()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<ApplicationUser>>();
        var codeService = new RecoveryCodeService(db, passwordHasher);
        var user = CreateUser();
        Assert.True((await userManager.CreateAsync(user, "Initial1!Password")).Succeeded);
        var firstCodes = await codeService.GenerateAsync(user);
        var recoveryService = CreateRecoveryService(db, userManager, codeService);
        var phoneProofService = CreatePhoneProofService(db, userManager, passwordHasher);
        var firstAdminId = Guid.NewGuid();
        var secondAdminId = Guid.NewGuid();
        Assert.True((await userManager.CreateAsync(
            CreateAdmin(firstAdminId, "renewal.admin.one", "renewal-one@example.test"),
            "Admin1!Password")).Succeeded);
        Assert.True((await userManager.CreateAsync(
            CreateAdmin(secondAdminId, "renewal.admin.two", "renewal-two@example.test"),
            "Admin2!Password")).Succeeded);

        var request = await recoveryService.RequestCodeRenewalAsync(
            user.Email!,
            user.PhoneNumber!,
            IpHash("renewal-ip"));
        var requestId = request.RequestId!.Value;
        Assert.Equal(
            AccountRecoveryStatus.ManualReview,
            (await db.AccountRecoveryRequests.SingleAsync()).Status);
        Assert.False((await recoveryService.ApproveCodeRenewalAsync(
            requestId,
            secondAdminId,
            "No prueba del teléfono aún.")).Succeeded);

        var challenge = await phoneProofService.IssueAsync(requestId, firstAdminId);
        Assert.True(challenge.Succeeded);
        Assert.NotNull(challenge.ChallengeId);
        Assert.NotNull(challenge.VerificationCode);
        Assert.True((await phoneProofService.MarkDeliveredAsync(
            requestId,
            challenge.ChallengeId.Value,
            firstAdminId)).Succeeded);
        Assert.True((await phoneProofService.VerifyAsync(
            requestId,
            request.ContinuationCredential!,
            challenge.VerificationCode,
            IpHash("renewal-ip"))).Succeeded);

        var approval = await recoveryService.ApproveCodeRenewalAsync(
            requestId,
            secondAdminId,
            "Prueba de teléfono confirmada.");
        Assert.True(approval.Succeeded);
        Assert.Equal(RecoveryCodeService.CodeCount, approval.RecoveryCodes?.Count);
        foreach (var oldCode in firstCodes)
        {
            Assert.Null(await codeService.FindAvailableCodeAsync(user, oldCode));
        }

        foreach (var newCode in approval.RecoveryCodes!)
        {
            Assert.NotNull(await codeService.FindAvailableCodeAsync(user, newCode));
        }

        Assert.True((await recoveryService.MarkSecretDeliveredAsync(requestId, secondAdminId)).Succeeded);
    }

    [Fact]
    public async Task RejectingARecoveryRequestReleasesItsCodeBeforeOtpIssuance()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<ApplicationUser>>();
        var codeService = new RecoveryCodeService(db, passwordHasher);
        var user = CreateUser();
        Assert.True((await userManager.CreateAsync(user, "Initial1!Password")).Succeeded);
        var codes = await codeService.GenerateAsync(user);
        var recoveryService = CreateRecoveryService(db, userManager, codeService);
        var firstAdminId = Guid.NewGuid();
        var secondAdminId = Guid.NewGuid();
        Assert.True((await userManager.CreateAsync(
            CreateAdmin(firstAdminId, "reject.admin.one", "reject-one@example.test"),
            "Admin1!Password")).Succeeded);
        Assert.True((await userManager.CreateAsync(
            CreateAdmin(secondAdminId, "reject.admin.two", "reject-two@example.test"),
            "Admin2!Password")).Succeeded);

        var request = await recoveryService.RequestAsync(
            user.Email!,
            user.PhoneNumber!,
            codes[0],
            IpHash("reject-ip"));
        var requestId = request.RequestId!.Value;
        Assert.True((await recoveryService.MarkForManualReviewAsync(
            requestId,
            firstAdminId,
            "Independent review required.")).Succeeded);
        Assert.True((await recoveryService.RejectAsync(
            requestId,
            secondAdminId,
            "Evidence was insufficient.")).Succeeded);
        Assert.Equal(AccountRecoveryStatus.Rejected, (await db.AccountRecoveryRequests.SingleAsync()).Status);
        Assert.NotNull(await codeService.FindAvailableCodeAsync(user, codes[0]));
        Assert.Empty(await db.AccountRecoveryVerificationChallenges.ToListAsync());
    }

    [Fact]
    public async Task UnconfirmedPhoneCanBeConfirmedByAdminDeliveredRecoveryOtp()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var codeService = new RecoveryCodeService(
            db,
            scope.ServiceProvider.GetRequiredService<IPasswordHasher<ApplicationUser>>());
        var user = CreateUser();
        user.PhoneNumberConfirmed = false;
        Assert.True((await userManager.CreateAsync(user, "Initial1!Password")).Succeeded);
        var codes = await codeService.GenerateAsync(user);
        var service = CreateRecoveryService(db, userManager, codeService);

        var result = await service.RequestAsync(
            user.Email!,
            user.PhoneNumber!,
            codes[0],
            IpHash("ip-hash"));

        Assert.True(result.Succeeded);
        var request = await db.AccountRecoveryRequests.SingleAsync();
        Assert.Equal(AccountRecoveryStatus.Pending, request.Status);
        Assert.False(user.PhoneNumberConfirmed);

        var adminId = Guid.NewGuid();
        var admin = CreateAdmin(adminId, "phone-proof.admin", "phone-proof.admin@example.test");
        Assert.True((await userManager.CreateAsync(admin, "Admin1!Password")).Succeeded);
        var passwordHasher = scope.ServiceProvider
            .GetRequiredService<IPasswordHasher<ApplicationUser>>();
        Assert.True((await service.ApproveAsync(
            request.Id,
            adminId,
            "Aprobación previa al OTP.")).Succeeded);
        var phoneProofService = CreatePhoneProofService(db, userManager, passwordHasher);
        var challenge = await phoneProofService.IssueAsync(request.Id, adminId);
        Assert.True(challenge.Succeeded);
        Assert.NotNull(challenge.ChallengeId);
        Assert.NotNull(challenge.VerificationCode);
        Assert.True((await phoneProofService.MarkDeliveredAsync(
            request.Id,
            challenge.ChallengeId.Value,
            adminId)).Succeeded);

        var invalidCode = ((int.Parse(challenge.VerificationCode) + 1) % 100_000_000)
            .ToString("D8");
        Assert.False((await phoneProofService.VerifyAsync(
            request.Id,
            result.ContinuationCredential!,
            invalidCode,
            IpHash("ip-hash"))).Succeeded);
        Assert.False(user.PhoneNumberConfirmed);

        Assert.True((await phoneProofService.VerifyAsync(
            request.Id,
            result.ContinuationCredential!,
            challenge.VerificationCode,
            IpHash("ip-hash"))).Succeeded);
        Assert.True(user.PhoneNumberConfirmed);
        Assert.NotNull(request.PhoneProofVerifiedAt);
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

    private static AccountRecoveryPhoneProofService CreatePhoneProofService(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IPasswordHasher<ApplicationUser> passwordHasher) =>
        new(
            db,
            userManager,
            passwordHasher,
            Options.Create(new AccountRecoveryOptions()),
            NullLogger<AccountRecoveryPhoneProofService>.Instance);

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
            PhoneNumberConfirmed = true,
            TimeZoneId = "UTC",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

    private static ApplicationUser CreateAdmin(Guid id, string userName, string email) =>
        new()
        {
            Id = id,
            UserName = userName,
            Email = email,
            DisplayName = userName,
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
