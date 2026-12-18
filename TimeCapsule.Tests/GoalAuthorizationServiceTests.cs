using Microsoft.EntityFrameworkCore;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Services.Goals;

namespace TimeCapsule.Tests;

public sealed class GoalAuthorizationServiceTests
{
    [Fact]
    public async Task GetPermissionsForGoalAsync_PersonalGoal_AllowsOwnerAndDeniesOutsider()
    {
        await using var db = CreateDb();
        var auth = new GoalAuthorizationService(db);
        var ownerId = Guid.NewGuid();
        var outsiderId = Guid.NewGuid();

        var ownerPerms = await auth.GetPermissionsForGoalAsync(ownerId, null, ownerId);
        var outsiderPerms = await auth.GetPermissionsForGoalAsync(ownerId, null, outsiderId);

        Assert.True(ownerPerms.CanView);
        Assert.True(ownerPerms.CanEdit);
        Assert.True(ownerPerms.CanUpdateProgress);
        Assert.True(ownerPerms.CanChangeStatus);
        Assert.True(ownerPerms.CanDelete);
        Assert.Null(ownerPerms.JourneyRole);

        Assert.Equal(GoalPermissions.None, outsiderPerms);
    }

    [Fact]
    public async Task GetPermissionsForGoalAsync_SharedJourneyRoles_EnforceOwnerEditorReaderAndOutsider()
    {
        await using var db = CreateDb();
        var ownerId = Guid.NewGuid();
        var editorId = Guid.NewGuid();
        var readerId = Guid.NewGuid();
        var outsiderId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var journey = new SharedJourney
        {
            Name = "Viaje compartido",
            OwnerId = ownerId,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.SharedJourneys.Add(journey);
        await db.SaveChangesAsync();

        db.SharedJourneyMembers.AddRange(
            new SharedJourneyMember { SharedJourneyId = journey.Id, UserId = ownerId, Role = SharedJourneyRole.Owner, JoinedAt = now },
            new SharedJourneyMember { SharedJourneyId = journey.Id, UserId = editorId, Role = SharedJourneyRole.Editor, JoinedAt = now },
            new SharedJourneyMember { SharedJourneyId = journey.Id, UserId = readerId, Role = SharedJourneyRole.Reader, JoinedAt = now });
        await db.SaveChangesAsync();

        var auth = new GoalAuthorizationService(db);

        var ownerPerms = await auth.GetPermissionsForGoalAsync(ownerId, journey.Id, ownerId);
        var editorPerms = await auth.GetPermissionsForGoalAsync(ownerId, journey.Id, editorId);
        var readerPerms = await auth.GetPermissionsForGoalAsync(ownerId, journey.Id, readerId);
        var outsiderPerms = await auth.GetPermissionsForGoalAsync(ownerId, journey.Id, outsiderId);

        Assert.True(ownerPerms.CanView);
        Assert.True(ownerPerms.CanEdit);
        Assert.True(ownerPerms.CanUpdateProgress);
        Assert.True(ownerPerms.CanChangeStatus);
        Assert.True(ownerPerms.CanDelete);
        Assert.Equal(SharedJourneyRole.Owner, ownerPerms.JourneyRole);

        Assert.True(editorPerms.CanView);
        Assert.True(editorPerms.CanEdit);
        Assert.True(editorPerms.CanUpdateProgress);
        Assert.True(editorPerms.CanChangeStatus);
        Assert.False(editorPerms.CanDelete);
        Assert.Equal(SharedJourneyRole.Editor, editorPerms.JourneyRole);

        Assert.True(readerPerms.CanView);
        Assert.False(readerPerms.CanEdit);
        Assert.False(readerPerms.CanUpdateProgress);
        Assert.False(readerPerms.CanChangeStatus);
        Assert.False(readerPerms.CanDelete);
        Assert.Equal(SharedJourneyRole.Reader, readerPerms.JourneyRole);

        Assert.Equal(GoalPermissions.None, outsiderPerms);
    }

    [Fact]
    public async Task GetPermissionsForGoalAsync_DirectGoalParticipants_EnforceEditorReaderAndDenyOutsider()
    {
        await using var db = CreateDb();
        var ownerId = Guid.NewGuid();
        var invitedEditorId = Guid.NewGuid();
        var invitedReaderId = Guid.NewGuid();
        var outsiderId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var journey = new SharedJourney
        {
            Name = "Metas del equipo",
            OwnerId = ownerId,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.SharedJourneys.Add(journey);
        await db.SaveChangesAsync();

        var goal = new Goal
        {
            Title = "Objetivo colaborativo",
            OwnerId = ownerId,
            SharedJourneyId = journey.Id,
            StartDate = DateOnly.FromDateTime(DateTime.UtcNow),
            CreatedAt = now,
            UpdatedAt = now
        };
        db.Goals.Add(goal);
        await db.SaveChangesAsync();

        db.GoalParticipants.AddRange(
            new GoalParticipant { GoalId = goal.Id, UserId = invitedEditorId, Role = GoalParticipantRole.Editor, JoinedAt = now },
            new GoalParticipant { GoalId = goal.Id, UserId = invitedReaderId, Role = GoalParticipantRole.Reader, JoinedAt = now });
        await db.SaveChangesAsync();

        var auth = new GoalAuthorizationService(db);

        var editorPerms = await auth.GetPermissionsForGoalAsync(ownerId, journey.Id, invitedEditorId, goalId: goal.Id);
        var readerPerms = await auth.GetPermissionsForGoalAsync(ownerId, journey.Id, invitedReaderId, goalId: goal.Id);
        var outsiderPerms = await auth.GetPermissionsForGoalAsync(ownerId, journey.Id, outsiderId, goalId: goal.Id);

        Assert.True(editorPerms.CanView);
        Assert.True(editorPerms.CanEdit);
        Assert.True(editorPerms.CanUpdateProgress);
        Assert.True(editorPerms.CanChangeStatus);
        Assert.False(editorPerms.CanDelete);
        Assert.Null(editorPerms.JourneyRole);

        Assert.True(readerPerms.CanView);
        Assert.False(readerPerms.CanEdit);
        Assert.False(readerPerms.CanUpdateProgress);
        Assert.False(readerPerms.CanChangeStatus);
        Assert.False(readerPerms.CanDelete);

        Assert.Equal(GoalPermissions.None, outsiderPerms);
    }

    [Fact]
    public async Task CanCreateInSharedJourneyAsync_RespectsMembershipRoleAndArchiveFlag()
    {
        await using var db = CreateDb();
        var ownerId = Guid.NewGuid();
        var editorId = Guid.NewGuid();
        var readerId = Guid.NewGuid();
        var outsiderId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var activeJourney = new SharedJourney { Name = "Activo", OwnerId = ownerId, CreatedAt = now, UpdatedAt = now, IsArchived = false };
        var archivedJourney = new SharedJourney { Name = "Archivado", OwnerId = ownerId, CreatedAt = now, UpdatedAt = now, IsArchived = true };
        db.SharedJourneys.AddRange(activeJourney, archivedJourney);
        await db.SaveChangesAsync();

        db.SharedJourneyMembers.AddRange(
            new SharedJourneyMember { SharedJourneyId = activeJourney.Id, UserId = ownerId, Role = SharedJourneyRole.Owner, JoinedAt = now },
            new SharedJourneyMember { SharedJourneyId = activeJourney.Id, UserId = editorId, Role = SharedJourneyRole.Editor, JoinedAt = now },
            new SharedJourneyMember { SharedJourneyId = activeJourney.Id, UserId = readerId, Role = SharedJourneyRole.Reader, JoinedAt = now },
            new SharedJourneyMember { SharedJourneyId = archivedJourney.Id, UserId = ownerId, Role = SharedJourneyRole.Owner, JoinedAt = now });
        await db.SaveChangesAsync();

        var auth = new GoalAuthorizationService(db);

        Assert.Equal((true, true, false, true), await auth.CanCreateInSharedJourneyAsync(activeJourney.Id, ownerId));
        Assert.Equal((true, true, false, true), await auth.CanCreateInSharedJourneyAsync(activeJourney.Id, editorId));
        Assert.Equal((true, true, false, false), await auth.CanCreateInSharedJourneyAsync(activeJourney.Id, readerId));
        Assert.Equal((true, false, false, false), await auth.CanCreateInSharedJourneyAsync(activeJourney.Id, outsiderId));
        Assert.Equal((true, true, true, false), await auth.CanCreateInSharedJourneyAsync(archivedJourney.Id, ownerId));
        Assert.Equal((false, false, false, false), await auth.CanCreateInSharedJourneyAsync(9999, ownerId));
    }

    private static ApplicationDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }
}
