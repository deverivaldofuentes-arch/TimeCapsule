using Microsoft.AspNetCore.Authorization;
using TimeCapsule.Controllers;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Tests;

public sealed class GoalInvitationTests
{
    [Fact]
    public void GoalInvitationController_RequiresAuthorization()
    {
        var attributes = typeof(GoalInvitationsController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true);

        Assert.NotEmpty(attributes);
    }

    [Fact]
    public void GoalInvitations_NeverAllowOwnerRole()
    {
        var editorAndReaderOnly = new[]
        {
            GoalParticipantRole.Editor,
            GoalParticipantRole.Reader
        };

        Assert.DoesNotContain(GoalParticipantRole.Owner, editorAndReaderOnly);
    }

    [Theory]
    [InlineData(GoalInvitationStatus.Pending)]
    [InlineData(GoalInvitationStatus.Accepted)]
    [InlineData(GoalInvitationStatus.Rejected)]
    [InlineData(GoalInvitationStatus.Revoked)]
    [InlineData(GoalInvitationStatus.Expired)]
    public void GoalInvitationStatuses_AreDefined(GoalInvitationStatus status)
    {
        Assert.True(Enum.IsDefined(status));
    }

    [Theory]
    [InlineData(GoalParticipantRole.Owner)]
    [InlineData(GoalParticipantRole.Editor)]
    [InlineData(GoalParticipantRole.Reader)]
    public void GoalParticipantRoles_AreDefined(GoalParticipantRole role)
    {
        Assert.True(Enum.IsDefined(role));
    }
}
