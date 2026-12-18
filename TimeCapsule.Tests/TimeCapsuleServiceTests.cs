using Microsoft.EntityFrameworkCore;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.TimeCapsules;
using TimeCapsule.Services.TimeCapsules;
using TimeCapsuleEntity = TimeCapsule.Models.Entities.TimeCapsule;

namespace TimeCapsule.Tests;

public sealed class TimeCapsuleServiceTests
{
    [Fact]
    public async Task CreateAsync_WithFutureDate_CreatesSealedCapsule_AndRejectsPastDate()
    {
        await using var db = CreateDb();
        var userId = SeedUser(db, "owner@example.test");
        await db.SaveChangesAsync();

        var service = new TimeCapsuleService(db);

        var pastResult = await service.CreateAsync(userId, new TimeCapsuleFormViewModel
        {
            Title = "Carta vencida",
            Content = "No debe guardarse",
            OpeningDateLocal = DateTime.UtcNow.AddMinutes(-5)
        });

        Assert.False(pastResult.Succeeded);
        Assert.Equal(TimeCapsuleOperationStatus.ValidationFailed, pastResult.Status);

        var futureResult = await service.CreateAsync(userId, new TimeCapsuleFormViewModel
        {
            Title = "  Carta al futuro  ",
            Content = "  Mensaje secreto  ",
            OpeningDateLocal = DateTime.UtcNow.AddDays(5)
        });

        Assert.True(futureResult.Succeeded);
        Assert.NotNull(futureResult.CapsuleId);

        var saved = await db.TimeCapsules.SingleAsync(c => c.Id == futureResult.CapsuleId!.Value);
        Assert.Equal(TimeCapsuleStatus.Sealed, saved.Status);
        Assert.Null(saved.OpenedAt);
        Assert.Equal("Carta al futuro", saved.Title);
        Assert.Equal("Mensaje secreto", saved.Content);
    }

    [Fact]
    public async Task GetDetailsAsync_WhenSealed_DoesNotExposeContentOrAllowOpening_AndHidesFromOtherUsers()
    {
        await using var db = CreateDb();
        var ownerId = SeedUser(db, "owner@example.test");
        var otherUserId = SeedUser(db, "other@example.test");
        var now = DateTimeOffset.UtcNow;

        var sealedCapsule = new TimeCapsuleEntity
        {
            UserId = ownerId,
            Title = "Cápsula protegida",
            Content = "Contenido confidencial que no debe filtrarse",
            CreatedAt = now,
            OpeningDate = now.AddDays(10),
            Status = TimeCapsuleStatus.Sealed
        };
        db.TimeCapsules.Add(sealedCapsule);
        await db.SaveChangesAsync();

        var service = new TimeCapsuleService(db);

        var ownerDetails = await service.GetDetailsAsync(sealedCapsule.Id, ownerId);
        var outsiderDetails = await service.GetDetailsAsync(sealedCapsule.Id, otherUserId);

        Assert.True(ownerDetails.Succeeded);
        Assert.NotNull(ownerDetails.Data);
        Assert.Equal(TimeCapsuleStatus.Sealed, ownerDetails.Data!.Status);
        Assert.Null(ownerDetails.Data.Content);
        Assert.False(ownerDetails.Data.CanOpen);

        Assert.Equal(TimeCapsuleOperationStatus.NotFound, outsiderDetails.Status);
        Assert.Null(outsiderDetails.Data);
    }

    [Fact]
    public async Task GetIndexAsync_TransitionsStatusFromSealedToAvailableWhenOpeningDateElapses()
    {
        await using var db = CreateDb();
        var ownerId = SeedUser(db, "owner@example.test");
        var now = DateTimeOffset.UtcNow;

        db.TimeCapsules.AddRange(
            new TimeCapsuleEntity
            {
                UserId = ownerId,
                Title = "Aún sellada",
                Content = "Secreto 1",
                CreatedAt = now.AddDays(-2),
                OpeningDate = now.AddDays(3),
                Status = TimeCapsuleStatus.Sealed
            },
            new TimeCapsuleEntity
            {
                UserId = ownerId,
                Title = "Fecha alcanzada",
                Content = "Secreto 2",
                CreatedAt = now.AddDays(-5),
                OpeningDate = now.AddMinutes(-1),
                Status = TimeCapsuleStatus.Sealed
            },
            new TimeCapsuleEntity
            {
                UserId = ownerId,
                Title = "Ya abierta",
                Content = "Secreto 3",
                CreatedAt = now.AddDays(-10),
                OpeningDate = now.AddDays(-2),
                Status = TimeCapsuleStatus.Opened,
                OpenedAt = now.AddDays(-1)
            });
        await db.SaveChangesAsync();

        var service = new TimeCapsuleService(db);
        var index = await service.GetIndexAsync(ownerId);

        Assert.Equal(3, index.Capsules.Count);
        Assert.Equal(TimeCapsuleStatus.Opened, index.Capsules.Single(c => c.Title == "Ya abierta").Status);
        Assert.Equal(TimeCapsuleStatus.Available, index.Capsules.Single(c => c.Title == "Fecha alcanzada").Status);
        Assert.Equal(TimeCapsuleStatus.Sealed, index.Capsules.Single(c => c.Title == "Aún sellada").Status);
    }

    [Fact]
    public async Task GetDetailsAsync_WhenAlreadyOpened_ExposesContentToOwnerOnly()
    {
        await using var db = CreateDb();
        var ownerId = SeedUser(db, "owner@example.test");
        var now = DateTimeOffset.UtcNow;

        var openedCapsule = new TimeCapsuleEntity
        {
            UserId = ownerId,
            Title = "Cápsula abierta",
            Content = "Recuerdo desbloqueado",
            CreatedAt = now.AddDays(-10),
            OpeningDate = now.AddDays(-2),
            Status = TimeCapsuleStatus.Opened,
            OpenedAt = now.AddDays(-1)
        };
        db.TimeCapsules.Add(openedCapsule);
        await db.SaveChangesAsync();

        var service = new TimeCapsuleService(db);
        var details = await service.GetDetailsAsync(openedCapsule.Id, ownerId);

        Assert.True(details.Succeeded);
        Assert.NotNull(details.Data);
        Assert.Equal(TimeCapsuleStatus.Opened, details.Data!.Status);
        Assert.Equal("Recuerdo desbloqueado", details.Data.Content);
        Assert.False(details.Data.CanOpen);
    }

    private static Guid SeedUser(ApplicationDbContext db, string email)
    {
        var id = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        db.Users.Add(new ApplicationUser
        {
            Id = id,
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            DisplayName = email.Split('@')[0],
            TimeZoneId = "UTC",
            CreatedAt = now,
            UpdatedAt = now
        });
        return id;
    }

    private static ApplicationDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }
}
