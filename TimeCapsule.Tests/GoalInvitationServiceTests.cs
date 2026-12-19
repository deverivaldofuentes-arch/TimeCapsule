using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.Goals;
using TimeCapsule.Services.Goals;

namespace TimeCapsule.Tests;

public sealed class GoalInvitationServiceTests
{
    [Fact]
    public async Task InviteUsersAsync_RejectsOwnerRole_AndRejectsUnauthorizedReader()
    {
        await using var db = CreateDb();
        var (ownerId, readerId, candidateId, goalId) = await SeedSharedGoalScenarioAsync(db);
        var service = CreateService(db);

        var ownerRoleResult = await service.InviteUsersAsync(
            goalId,
            ownerId,
            new CreateGoalInvitationsViewModel
            {
                UserIds = [candidateId],
                Role = GoalParticipantRole.Owner
            });

        Assert.False(ownerRoleResult.Succeeded);
        Assert.Equal(GoalOperationStatus.ValidationFailed, ownerRoleResult.Status);
        Assert.Empty(db.GoalInvitations);

        var selfInviteResult = await service.InviteUsersAsync(
            goalId,
            ownerId,
            new CreateGoalInvitationsViewModel
            {
                UserIds = [ownerId],
                Role = GoalParticipantRole.Reader
            });

        Assert.False(selfInviteResult.Succeeded);
        Assert.Equal(GoalOperationStatus.ValidationFailed, selfInviteResult.Status);

        var readerAttemptResult = await service.InviteUsersAsync(
            goalId,
            readerId,
            new CreateGoalInvitationsViewModel
            {
                UserIds = [candidateId],
                Role = GoalParticipantRole.Reader
            });

        Assert.False(readerAttemptResult.Succeeded);
        Assert.Equal(GoalOperationStatus.Forbidden, readerAttemptResult.Status);
    }

    [Fact]
    public async Task AcceptAsync_ValidPendingInvitation_CreatesParticipantWithAssignedRoleAndMarksAccepted()
    {
        await using var db = CreateDb();
        var (ownerId, _, invitedUserId, goalId) = await SeedSharedGoalScenarioAsync(db);
        var now = DateTimeOffset.UtcNow;

        var invitation = new GoalInvitation
        {
            Id = Guid.NewGuid(),
            GoalId = goalId,
            InvitedByUserId = ownerId,
            InvitedUserId = invitedUserId,
            Role = GoalParticipantRole.Editor,
            Status = GoalInvitationStatus.Pending,
            CreatedAt = now,
            ExpiresAt = now.AddDays(7)
        };
        db.GoalInvitations.Add(invitation);
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var result = await service.AcceptAsync(invitation.Id, invitedUserId);

        Assert.True(result.Succeeded);
        Assert.Equal(goalId, result.GoalId);

        var updatedInvitation = await db.GoalInvitations.SingleAsync(i => i.Id == invitation.Id);
        Assert.Equal(GoalInvitationStatus.Accepted, updatedInvitation.Status);
        Assert.NotNull(updatedInvitation.RespondedAt);

        var participant = await db.GoalParticipants.SingleAsync(p => p.GoalId == goalId && p.UserId == invitedUserId);
        Assert.Equal(GoalParticipantRole.Editor, participant.Role);
    }

    [Fact]
    public async Task AcceptAsync_ExpiredInvitation_MarksExpiredAndDoesNotAddParticipant()
    {
        await using var db = CreateDb();
        var (ownerId, _, invitedUserId, goalId) = await SeedSharedGoalScenarioAsync(db);
        var now = DateTimeOffset.UtcNow;

        var invitation = new GoalInvitation
        {
            Id = Guid.NewGuid(),
            GoalId = goalId,
            InvitedByUserId = ownerId,
            InvitedUserId = invitedUserId,
            Role = GoalParticipantRole.Reader,
            Status = GoalInvitationStatus.Pending,
            CreatedAt = now.AddDays(-8),
            ExpiresAt = now.AddMinutes(-1)
        };
        db.GoalInvitations.Add(invitation);
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var result = await service.AcceptAsync(invitation.Id, invitedUserId);

        Assert.False(result.Succeeded);
        Assert.Equal(GoalOperationStatus.ValidationFailed, result.Status);

        var updatedInvitation = await db.GoalInvitations.SingleAsync(i => i.Id == invitation.Id);
        Assert.Equal(GoalInvitationStatus.Expired, updatedInvitation.Status);
        Assert.NotNull(updatedInvitation.RespondedAt);
        Assert.Empty(db.GoalParticipants);
    }

    [Fact]
    public async Task AcceptAsync_DifferentUserOrRevokedInvitation_IsRejectedWithoutAddingParticipant()
    {
        await using var db = CreateDb();
        var (ownerId, readerId, invitedUserId, goalId) = await SeedSharedGoalScenarioAsync(db);
        var now = DateTimeOffset.UtcNow;

        var pendingForOther = new GoalInvitation
        {
            Id = Guid.NewGuid(),
            GoalId = goalId,
            InvitedByUserId = ownerId,
            InvitedUserId = invitedUserId,
            Role = GoalParticipantRole.Reader,
            Status = GoalInvitationStatus.Pending,
            CreatedAt = now,
            ExpiresAt = now.AddDays(3)
        };
        var revokedInvitation = new GoalInvitation
        {
            Id = Guid.NewGuid(),
            GoalId = goalId,
            InvitedByUserId = ownerId,
            InvitedUserId = invitedUserId,
            Role = GoalParticipantRole.Reader,
            Status = GoalInvitationStatus.Revoked,
            CreatedAt = now.AddDays(-1),
            ExpiresAt = now.AddDays(6),
            RespondedAt = now
        };
        db.GoalInvitations.AddRange(pendingForOther, revokedInvitation);
        await db.SaveChangesAsync();

        var service = CreateService(db);

        var wrongUserResult = await service.AcceptAsync(pendingForOther.Id, readerId);
        var revokedResult = await service.AcceptAsync(revokedInvitation.Id, invitedUserId);

        Assert.Equal(GoalOperationStatus.Forbidden, wrongUserResult.Status);
        Assert.Equal(GoalOperationStatus.ValidationFailed, revokedResult.Status);
        Assert.Empty(db.GoalParticipants);
    }

    [Fact]
    public async Task GetMyInvitationsAsync_ReturnsOnlyRecipientPendingInvitationWithDetails()
    {
        await using var db = CreateDb();
        var (ownerId, _, invitedUserId, goalId) = await SeedSharedGoalScenarioAsync(db);
        var otherUserId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        db.GoalInvitations.AddRange(
            new GoalInvitation
            {
                Id = Guid.NewGuid(),
                GoalId = goalId,
                InvitedByUserId = ownerId,
                InvitedUserId = invitedUserId,
                Role = GoalParticipantRole.Reader,
                Status = GoalInvitationStatus.Pending,
                CreatedAt = now,
                ExpiresAt = now.AddDays(7)
            },
            new GoalInvitation
            {
                Id = Guid.NewGuid(),
                GoalId = goalId,
                InvitedByUserId = ownerId,
                InvitedUserId = otherUserId,
                Role = GoalParticipantRole.Editor,
                Status = GoalInvitationStatus.Pending,
                CreatedAt = now,
                ExpiresAt = now.AddDays(7)
            });
        await db.SaveChangesAsync();

        var invitations = await CreateService(db).GetMyInvitationsAsync(invitedUserId);

        var invitation = Assert.Single(invitations);
        Assert.Equal("Objetivo compartido", invitation.GoalTitle);
        Assert.Equal(GoalParticipantRole.Reader, invitation.Role);
        Assert.Equal(GoalInvitationStatus.Pending, invitation.Status);
    }

    [Fact]
    public async Task RejectAsync_ReaderInvitation_DoesNotCreateParticipantAndCannotBeRepeated()
    {
        await using var db = CreateDb();
        var (ownerId, _, invitedUserId, goalId) = await SeedSharedGoalScenarioAsync(db);
        var now = DateTimeOffset.UtcNow;
        var invitation = new GoalInvitation
        {
            Id = Guid.NewGuid(),
            GoalId = goalId,
            InvitedByUserId = ownerId,
            InvitedUserId = invitedUserId,
            Role = GoalParticipantRole.Reader,
            Status = GoalInvitationStatus.Pending,
            CreatedAt = now,
            ExpiresAt = now.AddDays(7)
        };
        db.GoalInvitations.Add(invitation);
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var rejected = await service.RejectAsync(invitation.Id, invitedUserId);
        var repeated = await service.RejectAsync(invitation.Id, invitedUserId);

        Assert.True(rejected.Succeeded);
        Assert.False(repeated.Succeeded);
        Assert.Equal(GoalInvitationStatus.Rejected, invitation.Status);
        Assert.NotNull(invitation.RespondedAt);
        Assert.Empty(db.GoalParticipants);
    }

    [Fact]
    public async Task SearchUsersAsync_MatchesOnlyNormalizedEmailAndRequiresTwoCharacters()
    {
        await using var db = CreateDb();
        var now = DateTimeOffset.UtcNow;
        var current = CreateUser("current@example.test", now);
        var matching = CreateUser("emanuel.perez@example.test", now);
        var nameOnly = CreateUser("other@example.test", now);
        matching.DisplayName = "Account";
        nameOnly.DisplayName = "Emanuel Perez";
        nameOnly.UserName = "emanuel.user";
        db.Users.AddRange(current, matching, nameOnly);
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var shortQuery = await service.SearchUsersAsync(current.Id, "e");
        var matches = await service.SearchUsersAsync(current.Id, "EMANUEL");

        Assert.Empty(shortQuery);
        var result = Assert.Single(matches);
        Assert.Equal(matching.Id, result.Id);
        Assert.Equal(matching.Email, result.Email);
    }

    [Fact]
    public async Task GetAvailableUsersAsync_SearchesOnlyEmailAndReturnsEmailOnlyResult()
    {
        await using var db = CreateDb();
        var (ownerId, _, candidateId, goalId) = await SeedSharedGoalScenarioAsync(db);
        var candidate = await db.Users.SingleAsync(u => u.Id == candidateId);
        candidate.Email = "available.person@example.test";
        candidate.NormalizedEmail = "AVAILABLE.PERSON@EXAMPLE.TEST";
        candidate.DisplayName = "SearchTerm Display Name";
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var available = await service.GetAvailableUsersAsync(goalId, ownerId, "searchterm");
        var matches = await service.GetAvailableUsersAsync(goalId, ownerId, "available.person");

        Assert.Empty(available.Data!);
        var result = Assert.Single(matches.Data!);
        Assert.Equal(candidateId, result.Id);
        Assert.Equal(candidate.Email, result.Email);
    }

    [Fact]
    public async Task SearchUsersAsync_LimitsResultsToTen()
    {
        await using var db = CreateDb();
        var now = DateTimeOffset.UtcNow;
        var current = CreateUser("current@example.test", now);
        var matches = Enumerable.Range(0, 12)
            .Select(index => CreateUser($"match{index}@example.test", now))
            .ToList();
        db.Users.AddRange([current, .. matches]);
        await db.SaveChangesAsync();

        var result = await CreateService(db).SearchUsersAsync(current.Id, "match");

        Assert.Equal(10, result.Count);
        Assert.All(result, item => Assert.Contains("match", item.Email, StringComparison.OrdinalIgnoreCase));
    }

    private static GoalInvitationService CreateService(ApplicationDbContext db) =>
        new(db, new GoalAuthorizationService(db), NullLogger<GoalInvitationService>.Instance);

    private static async Task<(Guid OwnerId, Guid ReaderId, Guid CandidateId, int GoalId)> SeedSharedGoalScenarioAsync(
        ApplicationDbContext db)
    {
        var now = DateTimeOffset.UtcNow;
        var owner = CreateUser("owner@example.test", now);
        var reader = CreateUser("reader@example.test", now);
        var candidate = CreateUser("candidate@example.test", now);
        db.Users.AddRange(owner, reader, candidate);

        var journey = new SharedJourney
        {
            Name = "Proyecto conjunto",
            OwnerId = owner.Id,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.SharedJourneys.Add(journey);
        await db.SaveChangesAsync();

        db.SharedJourneyMembers.AddRange(
            new SharedJourneyMember { SharedJourneyId = journey.Id, UserId = owner.Id, Role = SharedJourneyRole.Owner, JoinedAt = now },
            new SharedJourneyMember { SharedJourneyId = journey.Id, UserId = reader.Id, Role = SharedJourneyRole.Reader, JoinedAt = now });

        var goal = new Goal
        {
            Title = "Objetivo compartido",
            OwnerId = owner.Id,
            SharedJourneyId = journey.Id,
            StartDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Status = GoalStatus.Active,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.Goals.Add(goal);
        await db.SaveChangesAsync();

        return (owner.Id, reader.Id, candidate.Id, goal.Id);
    }

    private static ApplicationUser CreateUser(string email, DateTimeOffset now) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            DisplayName = email.Split('@')[0],
            TimeZoneId = "UTC",
            CreatedAt = now,
            UpdatedAt = now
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
