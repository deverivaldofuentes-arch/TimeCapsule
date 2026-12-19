using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Services.Dashboard;

namespace TimeCapsule.Tests;

public sealed class DashboardServiceTests
{
    [Fact]
    public async Task GetAsync_IncludesSharedGoalsForJourneyMembersAndDirectParticipants()
    {
        await using var db = CreateDb();
        var now = DateTimeOffset.UtcNow;
        var owner = CreateUser("owner@example.test", now);
        var journeyMember = CreateUser("member@example.test", now);
        var directParticipant = CreateUser("participant@example.test", now);
        var outsider = CreateUser("outsider@example.test", now);
        db.Users.AddRange(owner, journeyMember, directParticipant, outsider);

        var journey = new SharedJourney
        {
            Name = "Viaje compartido",
            OwnerId = owner.Id,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.SharedJourneys.Add(journey);
        await db.SaveChangesAsync();

        db.SharedJourneyMembers.AddRange(
            new SharedJourneyMember
            {
                SharedJourneyId = journey.Id,
                UserId = owner.Id,
                Role = SharedJourneyRole.Owner,
                JoinedAt = now
            },
            new SharedJourneyMember
            {
                SharedJourneyId = journey.Id,
                UserId = journeyMember.Id,
                Role = SharedJourneyRole.Reader,
                JoinedAt = now
            });

        var goal = new Goal
        {
            Title = "Meta compartida",
            OwnerId = owner.Id,
            SharedJourneyId = journey.Id,
            StartDate = DateOnly.FromDateTime(now.UtcDateTime),
            CreatedAt = now,
            UpdatedAt = now
        };
        db.Goals.Add(goal);
        await db.SaveChangesAsync();

        db.GoalParticipants.AddRange(
            new GoalParticipant
            {
                GoalId = goal.Id,
                UserId = owner.Id,
                Role = GoalParticipantRole.Owner,
                JoinedAt = now
            },
            new GoalParticipant
            {
                GoalId = goal.Id,
                UserId = directParticipant.Id,
                Role = GoalParticipantRole.Reader,
                JoinedAt = now
            });
        await db.SaveChangesAsync();

        var service = new DashboardService(db);
        var memberDashboard = await service.GetAsync(journeyMember.Id);
        var participantDashboard = await service.GetAsync(directParticipant.Id);
        var outsiderDashboard = await service.GetAsync(outsider.Id);

        Assert.Contains(memberDashboard.Goals, item => item.Id == goal.Id);
        Assert.Contains(participantDashboard.Goals, item => item.Id == goal.Id);
        Assert.Equal(
            new[] { "member", "owner", "participant" },
            participantDashboard.Goals.Single().CollaboratorNames.OrderBy(name => name));
        Assert.Empty(outsiderDashboard.Goals);
        Assert.Equal(0, outsiderDashboard.ActiveGoalCount);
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
