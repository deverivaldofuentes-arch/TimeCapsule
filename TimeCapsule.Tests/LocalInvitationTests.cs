using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.SharedJourneys;
using TimeCapsule.Services.SharedJourneys;

namespace TimeCapsule.Tests;

public sealed class LocalInvitationTests
{
    [Fact]
    public async Task Invite_IsPersistedInRecipientInboxAndCanBeAcceptedOnce()
    {
        await using var db = CreateDb();
        var owner = CreateUser("owner@example.test");
        var recipient = CreateUser("recipient@example.test");
        db.Users.AddRange(owner, recipient);
        var journey = new SharedJourney
        {
            Name = "Local journey",
            OwnerId = owner.Id,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.SharedJourneys.Add(journey);
        await db.SaveChangesAsync();
        db.SharedJourneyMembers.Add(new SharedJourneyMember
        {
            SharedJourneyId = journey.Id,
            UserId = owner.Id,
            Role = SharedJourneyRole.Owner,
            JoinedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var invite = new InviteSharedJourneyMemberViewModel
        {
            SharedJourneyId = journey.Id,
            InvitedUserId = recipient.Id,
            Email = recipient.Email!,
            Role = SharedJourneyRole.Reader
        };
        var result = await service.InviteAsync(journey.Id, owner.Id, invite);
        var duplicate = await service.InviteAsync(journey.Id, owner.Id, invite);
        var inbox = await service.GetIndexAsync(recipient.Id);
        var persistedInvitation = await db.Invitations.SingleAsync();

        Assert.True(result.Succeeded);
        Assert.Equal(SharedJourneyOperationStatus.Conflict, duplicate.Status);
        Assert.Null(persistedInvitation.TokenHash);
        Assert.Equal(recipient.Id, persistedInvitation.InvitedUserId);
        Assert.Single(inbox.Invitations);
        Assert.Equal(persistedInvitation.Id, inbox.Invitations[0].Id);
        Assert.Equal(owner.UserName, inbox.Invitations[0].InvitedByUserName);
        Assert.Equal(owner.Email, inbox.Invitations[0].InvitedByEmail);

        var journeyDetails = await service.GetDetailsAsync(journey.Id, owner.Id);
        Assert.Equal(recipient.UserName, journeyDetails.Data!.Invitations.Single().InvitedUserName);
        Assert.Equal(recipient.Email, journeyDetails.Data.Invitations.Single().InvitedEmail);

        var accepted = await service.AcceptInvitationAsync(recipient.Id, persistedInvitation.Id);
        var repeated = await service.AcceptInvitationAsync(recipient.Id, persistedInvitation.Id);

        Assert.True(accepted.Succeeded);
        Assert.False(repeated.Succeeded);
        Assert.Equal(InvitationStatus.Accepted, persistedInvitation.Status);
        Assert.Contains(await db.SharedJourneyMembers.ToListAsync(), member =>
            member.SharedJourneyId == journey.Id &&
            member.UserId == recipient.Id &&
            member.Role == SharedJourneyRole.Reader);
    }

    [Fact]
    public async Task Invite_CanBeRejectedFromRecipientInbox()
    {
        await using var db = CreateDb();
        var owner = CreateUser("owner@example.test");
        var recipient = CreateUser("recipient@example.test");
        db.Users.AddRange(owner, recipient);
        var journey = new SharedJourney
        {
            Name = "Local journey",
            OwnerId = owner.Id,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.SharedJourneys.Add(journey);
        await db.SaveChangesAsync();
        db.SharedJourneyMembers.Add(new SharedJourneyMember
        {
            SharedJourneyId = journey.Id,
            UserId = owner.Id,
            Role = SharedJourneyRole.Owner,
            JoinedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var result = await service.InviteAsync(
            journey.Id,
            owner.Id,
            new InviteSharedJourneyMemberViewModel
            {
                SharedJourneyId = journey.Id,
                InvitedUserId = recipient.Id,
                Email = recipient.Email!,
                Role = SharedJourneyRole.Editor
            });
        var invitation = await db.Invitations.SingleAsync();

        Assert.True(result.Succeeded);
        Assert.True((await service.RejectInvitationAsync(recipient.Id, invitation.Id)).Succeeded);
        Assert.Equal(InvitationStatus.Rejected, invitation.Status);
        Assert.DoesNotContain(await db.SharedJourneyMembers.ToListAsync(), member =>
            member.UserId == recipient.Id);
    }

    [Fact]
    public async Task Invite_RequiresSelectedAccountIdToMatchEmail()
    {
        await using var db = CreateDb();
        var owner = CreateUser("owner@example.test");
        var recipient = CreateUser("recipient@example.test");
        var other = CreateUser("other@example.test");
        db.Users.AddRange(owner, recipient, other);
        var journey = new SharedJourney
        {
            Name = "Local journey",
            OwnerId = owner.Id,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.SharedJourneys.Add(journey);
        await db.SaveChangesAsync();
        db.SharedJourneyMembers.Add(new SharedJourneyMember
        {
            SharedJourneyId = journey.Id,
            UserId = owner.Id,
            Role = SharedJourneyRole.Owner,
            JoinedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        var result = await CreateService(db).InviteAsync(
            journey.Id,
            owner.Id,
            new InviteSharedJourneyMemberViewModel
            {
                SharedJourneyId = journey.Id,
                InvitedUserId = recipient.Id,
                Email = other.Email!,
                Role = SharedJourneyRole.Editor
            });

        Assert.Equal(SharedJourneyOperationStatus.ValidationFailed, result.Status);
        Assert.Empty(db.Invitations);

        var missingSelection = await CreateService(db).InviteAsync(
            journey.Id,
            owner.Id,
            new InviteSharedJourneyMemberViewModel
            {
                SharedJourneyId = journey.Id,
                Email = recipient.Email!,
                Role = SharedJourneyRole.Editor
            });

        Assert.Equal(SharedJourneyOperationStatus.ValidationFailed, missingSelection.Status);
        Assert.Empty(db.Invitations);
    }

    private static SharedJourneyService CreateService(ApplicationDbContext db)
    {
        var store = new UserStore<ApplicationUser, IdentityRole<Guid>, ApplicationDbContext, Guid>(db);
        var userManager = new UserManager<ApplicationUser>(
            store,
            Options.Create(new IdentityOptions()),
            new PasswordHasher<ApplicationUser>(),
            [],
            [],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            null!,
            NullLogger<UserManager<ApplicationUser>>.Instance);
        return new SharedJourneyService(db, userManager, NullLogger<SharedJourneyService>.Instance);
    }

    private static ApplicationUser CreateUser(string email) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            DisplayName = email.Split('@')[0],
            TimeZoneId = "UTC",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

    private static ApplicationDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new ApplicationDbContext(options);
    }
}
