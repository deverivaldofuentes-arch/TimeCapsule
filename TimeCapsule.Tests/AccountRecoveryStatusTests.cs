using TimeCapsule.Models.Enums;
using TimeCapsule.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TimeCapsule.Tests;

public sealed class AccountRecoveryStatusTests
{
    [Fact]
    public void AdminRecoveryController_RequiresAdminRole()
    {
        var attribute = typeof(AdminRecoveryController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Single();

        Assert.Equal("Admin", attribute.Roles);
    }

    [Theory]
    [InlineData(AccountRecoveryStatus.Pending)]
    [InlineData(AccountRecoveryStatus.Approved)]
    [InlineData(AccountRecoveryStatus.Rejected)]
    [InlineData(AccountRecoveryStatus.Expired)]
    [InlineData(AccountRecoveryStatus.Used)]
    [InlineData(AccountRecoveryStatus.Cancelled)]
    [InlineData(AccountRecoveryStatus.ManualReview)]
    public void AccountRecoveryStatuses_AreDefined(AccountRecoveryStatus status)
    {
        Assert.True(Enum.IsDefined(status));
    }

    [Theory]
    [InlineData(WhatsAppDeliveryStatus.Pending)]
    [InlineData(WhatsAppDeliveryStatus.Sent)]
    [InlineData(WhatsAppDeliveryStatus.Failed)]
    public void WhatsAppDeliveryStatuses_AreDefined(WhatsAppDeliveryStatus status)
    {
        Assert.True(Enum.IsDefined(status));
    }
}
