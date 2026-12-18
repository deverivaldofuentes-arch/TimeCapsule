using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Services.Identity;

namespace TimeCapsule.Tests;

public sealed class TemporaryPasswordChangeMiddlewareTests
{
    [Fact]
    public async Task TemporaryPasswordSession_IsRestrictedToPasswordChangeAndLogout()
    {
        await using var db = CreateDbContext();
        var user = CreateTemporaryPasswordUser(DateTimeOffset.UtcNow.AddMinutes(5));
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var context = CreateContext(user.Id, "/Profile/Index");
        var nextCalled = false;
        var middleware = CreateMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context, db);

        Assert.False(nextCalled);
        Assert.Equal("/Account/ChangeTemporaryPassword", context.Response.Headers.Location);
    }

    [Fact]
    public async Task TemporaryPasswordSession_AllowsMandatoryChange()
    {
        await using var db = CreateDbContext();
        var user = CreateTemporaryPasswordUser(DateTimeOffset.UtcNow.AddMinutes(5));
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var context = CreateContext(user.Id, "/Account/ChangeTemporaryPassword");
        var nextCalled = false;
        var middleware = CreateMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context, db);

        Assert.True(nextCalled);
        Assert.Empty(context.Response.Headers.Location.ToString());
    }

    [Fact]
    public async Task ExpiredTemporaryPasswordSession_IsSignedOut()
    {
        await using var db = CreateDbContext();
        var user = CreateTemporaryPasswordUser(DateTimeOffset.UtcNow.AddMinutes(-1));
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddCookie(IdentityConstants.ApplicationScheme);
        using var provider = services.BuildServiceProvider();
        var context = CreateContext(user.Id, "/Account/ChangeTemporaryPassword");
        context.RequestServices = provider;
        var nextCalled = false;
        var middleware = CreateMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context, db);

        Assert.False(nextCalled);
        Assert.Equal("/Account/Login?temporaryPasswordExpired=true", context.Response.Headers.Location);
    }

    private static ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static ApplicationUser CreateTemporaryPasswordUser(DateTimeOffset expiresAt) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserName = "temporary.user",
            NormalizedUserName = "TEMPORARY.USER",
            Email = "temporary@example.test",
            NormalizedEmail = "TEMPORARY@EXAMPLE.TEST",
            DisplayName = "Temporary User",
            RequiresPasswordChange = true,
            TemporaryPasswordExpiresAt = expiresAt,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

    private static DefaultHttpContext CreateContext(Guid userId, string path)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId.ToString())],
            IdentityConstants.ApplicationScheme));
        return context;
    }

    private static TemporaryPasswordChangeMiddleware CreateMiddleware(RequestDelegate next) =>
        new(next, NullLogger<TemporaryPasswordChangeMiddleware>.Instance);
}
