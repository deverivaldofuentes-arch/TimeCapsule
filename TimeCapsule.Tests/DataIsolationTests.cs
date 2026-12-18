using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TimeCapsule.Controllers;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.Goals;
using TimeCapsule.Services.Goals;
using TimeCapsule.Services.Journal;
using TimeCapsule.Services.SharedJourneys;

namespace TimeCapsule.Tests;

public sealed class DataIsolationTests
{
    [Fact]
    public async Task GoalService_DirectParticipantCanSeeAcceptedSharedGoal()
    {
        await using var db = CreateDb();
        var now = DateTimeOffset.UtcNow;
        var owner = CreateUser("owner@example.test", now);
        var participant = CreateUser("participant@example.test", now);
        db.Users.AddRange(owner, participant);

        var journey = new SharedJourney
        {
            Name = "Viaje directo",
            OwnerId = owner.Id,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.SharedJourneys.Add(journey);
        await db.SaveChangesAsync();

        var goal = new Goal
        {
            Title = "Meta aceptada",
            OwnerId = owner.Id,
            SharedJourneyId = journey.Id,
            StartDate = DateOnly.FromDateTime(DateTime.UtcNow),
            CreatedAt = now,
            UpdatedAt = now
        };
        db.Goals.Add(goal);
        await db.SaveChangesAsync();

        db.GoalParticipants.Add(new GoalParticipant
        {
            GoalId = goal.Id,
            UserId = participant.Id,
            Role = GoalParticipantRole.Reader,
            JoinedAt = now
        });
        await db.SaveChangesAsync();

        var service = new GoalService(db, new GoalAuthorizationService(db), NullLogger<GoalService>.Instance);
        var result = await service.GetGoalsAsync(participant.Id, new GoalListFilterViewModel());

        Assert.Single(result.Items);
        Assert.Equal(goal.Id, result.Items[0].Id);
    }

    [Fact]
    public async Task GoalService_IsolatesPersonalGoalsFromExternalUsers_AndBlocksReaderEdit()
    {
        await using var db = CreateDb();
        var now = DateTimeOffset.UtcNow;
        var owner = CreateUser("owner@example.test", now);
        var reader = CreateUser("reader@example.test", now);
        var outsider = CreateUser("outsider@example.test", now);
        db.Users.AddRange(owner, reader, outsider);

        var journey = new SharedJourney
        {
            Name = "Viaje",
            OwnerId = owner.Id,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.SharedJourneys.Add(journey);
        await db.SaveChangesAsync();

        db.SharedJourneyMembers.AddRange(
            new SharedJourneyMember { SharedJourneyId = journey.Id, UserId = owner.Id, Role = SharedJourneyRole.Owner, JoinedAt = now },
            new SharedJourneyMember { SharedJourneyId = journey.Id, UserId = reader.Id, Role = SharedJourneyRole.Reader, JoinedAt = now });

        var personalGoal = new Goal
        {
            Title = "Meta privada de Owner",
            OwnerId = owner.Id,
            StartDate = DateOnly.FromDateTime(DateTime.UtcNow),
            CreatedAt = now,
            UpdatedAt = now
        };
        var sharedGoal = new Goal
        {
            Title = "Meta compartida",
            OwnerId = owner.Id,
            SharedJourneyId = journey.Id,
            StartDate = DateOnly.FromDateTime(DateTime.UtcNow),
            CreatedAt = now,
            UpdatedAt = now
        };
        db.Goals.AddRange(personalGoal, sharedGoal);
        await db.SaveChangesAsync();

        var service = new GoalService(db, new GoalAuthorizationService(db), NullLogger<GoalService>.Instance);

        var outsiderList = await service.GetGoalsAsync(outsider.Id, new GoalListFilterViewModel());
        var readerList = await service.GetGoalsAsync(reader.Id, new GoalListFilterViewModel());
        var outsiderPersonalDetails = await service.GetGoalDetailsAsync(personalGoal.Id, outsider.Id);
        var readerEditResult = await service.GetGoalForEditAsync(sharedGoal.Id, reader.Id);

        Assert.Empty(outsiderList.Items);
        Assert.Single(readerList.Items);
        Assert.Equal(sharedGoal.Id, readerList.Items[0].Id);
        Assert.Equal(GoalOperationStatus.Forbidden, outsiderPersonalDetails.Status);
        Assert.Equal(GoalOperationStatus.Forbidden, readerEditResult.Status);
    }

    [Fact]
    public async Task JournalService_IsolatesPersonalEntriesAndPreventsExternalDelete()
    {
        await using var db = CreateDb();
        var now = DateTimeOffset.UtcNow;
        var owner = CreateUser("owner@example.test", now);
        var reader = CreateUser("reader@example.test", now);
        var outsider = CreateUser("outsider@example.test", now);
        db.Users.AddRange(owner, reader, outsider);

        var journey = new SharedJourney
        {
            Name = "Diario compartido",
            OwnerId = owner.Id,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.SharedJourneys.Add(journey);
        await db.SaveChangesAsync();

        db.SharedJourneyMembers.AddRange(
            new SharedJourneyMember { SharedJourneyId = journey.Id, UserId = owner.Id, Role = SharedJourneyRole.Owner, JoinedAt = now },
            new SharedJourneyMember { SharedJourneyId = journey.Id, UserId = reader.Id, Role = SharedJourneyRole.Reader, JoinedAt = now });

        var personalEntry = new JournalEntry
        {
            UserId = owner.Id,
            Title = "Entrada privada",
            Content = "Contenido privado",
            EntryDate = now,
            CreatedAt = now,
            UpdatedAt = now
        };
        var sharedEntry = new JournalEntry
        {
            UserId = owner.Id,
            SharedJourneyId = journey.Id,
            Title = "Entrada del recorrido",
            Content = "Contenido visible para miembros",
            EntryDate = now,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.JournalEntries.AddRange(personalEntry, sharedEntry);
        await db.SaveChangesAsync();

        var service = new JournalService(db, NullLogger<JournalService>.Instance);

        var readerIndex = await service.GetIndexAsync(reader.Id, search: null, tag: null, page: 1);
        var readerPersonalDetails = await service.GetDetailsAsync(personalEntry.Id, reader.Id);
        var readerSharedDetails = await service.GetDetailsAsync(sharedEntry.Id, reader.Id);
        var outsiderSharedDetails = await service.GetDetailsAsync(sharedEntry.Id, outsider.Id);
        var outsiderDelete = await service.DeleteAsync(personalEntry.Id, outsider.Id, personalEntry.UpdatedAt.UtcTicks);

        Assert.Single(readerIndex.Entries);
        Assert.Equal(sharedEntry.Id, readerIndex.Entries[0].Id);
        Assert.Equal(JournalOperationStatus.Forbidden, readerPersonalDetails.Status);
        Assert.True(readerSharedDetails.Succeeded);
        Assert.False(readerSharedDetails.Data!.CanEdit);
        Assert.False(readerSharedDetails.Data.CanDelete);
        Assert.Equal(JournalOperationStatus.Forbidden, outsiderSharedDetails.Status);
        Assert.Equal(JournalOperationStatus.Forbidden, outsiderDelete.Status);
    }

    [Fact]
    public async Task SharedJourneyService_DeniesNonMembersAndBlocksRoleChangesByNonOwners()
    {
        await using var db = CreateDb();
        var now = DateTimeOffset.UtcNow;
        var owner = CreateUser("owner@example.test", now);
        var editor = CreateUser("editor@example.test", now);
        var reader = CreateUser("reader@example.test", now);
        var outsider = CreateUser("outsider@example.test", now);
        db.Users.AddRange(owner, editor, reader, outsider);

        var journey = new SharedJourney
        {
            Name = "Espacio privado",
            OwnerId = owner.Id,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.SharedJourneys.Add(journey);
        await db.SaveChangesAsync();

        db.SharedJourneyMembers.AddRange(
            new SharedJourneyMember { SharedJourneyId = journey.Id, UserId = owner.Id, Role = SharedJourneyRole.Owner, JoinedAt = now },
            new SharedJourneyMember { SharedJourneyId = journey.Id, UserId = editor.Id, Role = SharedJourneyRole.Editor, JoinedAt = now },
            new SharedJourneyMember { SharedJourneyId = journey.Id, UserId = reader.Id, Role = SharedJourneyRole.Reader, JoinedAt = now });
        await db.SaveChangesAsync();

        var service = CreateSharedJourneyService(db);

        var outsiderDetails = await service.GetDetailsAsync(journey.Id, outsider.Id);
        var editorRoleChangeAttempt = await service.ChangeMemberRoleAsync(
            journey.Id,
            editor.Id,
            reader.Id,
            SharedJourneyRole.Editor);

        Assert.Equal(SharedJourneyOperationStatus.NotFound, outsiderDetails.Status);
        Assert.Equal(SharedJourneyOperationStatus.Forbidden, editorRoleChangeAttempt.Status);
    }

    [Fact]
    public async Task MediaController_Get_ProtectsPrivateAssetsAndServesPublicProfilePhoto()
    {
        await using var db = CreateDb();
        var now = DateTimeOffset.UtcNow;
        var owner = CreateUser("owner@example.test", now);
        var otherUser = CreateUser("other@example.test", now);

        var privateAssetId = Guid.NewGuid();
        var publicAssetId = Guid.NewGuid();
        owner.PublicProfileEnabled = true;
        owner.ProfilePhotoImageId = publicAssetId;

        db.Users.AddRange(owner, otherUser);
        db.ImageAssets.AddRange(
            new ImageAsset
            {
                Id = privateAssetId,
                OwnerUserId = owner.Id,
                Kind = ImageAssetKind.MemoryBookCover,
                Content = [1, 2, 3, 4],
                MimeType = "image/webp",
                Extension = "webp",
                SizeBytes = 4,
                Width = 10,
                Height = 10,
                UploadedAt = now
            },
            new ImageAsset
            {
                Id = publicAssetId,
                OwnerUserId = owner.Id,
                Kind = ImageAssetKind.ProfilePhoto,
                Content = [5, 6, 7, 8],
                MimeType = "image/webp",
                Extension = "webp",
                SizeBytes = 4,
                Width = 10,
                Height = 10,
                UploadedAt = now
            });
        await db.SaveChangesAsync();

        var ownerController = CreateMediaController(db, owner.Id);
        var otherController = CreateMediaController(db, otherUser.Id);
        var anonController = CreateMediaController(db, null);

        var ownerPrivateResult = await ownerController.Get(privateAssetId, CancellationToken.None);
        var otherPrivateResult = await otherController.Get(privateAssetId, CancellationToken.None);
        var anonPrivateResult = await anonController.Get(privateAssetId, CancellationToken.None);
        var anonPublicResult = await anonController.Get(publicAssetId, CancellationToken.None);

        var privateFile = Assert.IsType<FileContentResult>(ownerPrivateResult);
        Assert.Equal("image/webp", privateFile.ContentType);
        Assert.Equal("private, max-age=300", ownerController.Response.Headers.CacheControl.ToString());

        var otherStatus = Assert.IsAssignableFrom<IStatusCodeActionResult>(otherPrivateResult);
        Assert.Equal(StatusCodes.Status404NotFound, otherStatus.StatusCode);

        var anonStatus = Assert.IsAssignableFrom<IStatusCodeActionResult>(anonPrivateResult);
        Assert.Equal(StatusCodes.Status404NotFound, anonStatus.StatusCode);

        var publicFile = Assert.IsType<FileContentResult>(anonPublicResult);
        Assert.Equal("image/webp", publicFile.ContentType);
    }

    private static MediaController CreateMediaController(ApplicationDbContext db, Guid? userId)
    {
        var httpContext = new DefaultHttpContext();
        if (userId.HasValue)
        {
            httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString())
            ], "TestAuth"));
        }

        return new MediaController(db)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };
    }

    private static SharedJourneyService CreateSharedJourneyService(ApplicationDbContext db)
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

        return new SharedJourneyService(
            db,
            userManager,
            NullLogger<SharedJourneyService>.Instance);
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
