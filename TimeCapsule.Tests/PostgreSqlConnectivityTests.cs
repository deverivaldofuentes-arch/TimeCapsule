using Microsoft.EntityFrameworkCore;
using Npgsql;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;

namespace TimeCapsule.Tests;

public sealed class PostgreSqlConnectivityTests
{
    [PostgreSqlFact]
    public async Task ConfiguredConnection_ExecutesPostgreSqlIdentityQuery()
    {
        await using var db = new TimeCapsuleDbContextFactory().CreateDbContext([]);
        await db.Database.OpenConnectionAsync();

        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = "SELECT current_database(), current_user";
        await using var reader = await command.ExecuteReaderAsync();

        Assert.True(await reader.ReadAsync());
        var database = reader.GetString(0);
        var user = reader.GetString(1);

        Assert.Equal("timecapsule_test", database);
        Assert.Equal("timecapsule_app", user);
        Console.WriteLine($"PostgreSQL connection verified: database={database}; user={user}");
    }

    [PostgreSqlFact]
    public async Task Database_HasAllMigrationsAndRestrictedApplicationRole()
    {
        await using var db = new TimeCapsuleDbContextFactory().CreateDbContext([]);

        var knownMigrations = db.Database.GetMigrations().ToArray();
        var appliedMigrations = (await db.Database.GetAppliedMigrationsAsync()).ToArray();
        Assert.Equal(knownMigrations, appliedMigrations);
        Assert.Equal(9, appliedMigrations.Length);

        await db.Database.OpenConnectionAsync();
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = """
            SELECT role.rolsuper, role.rolcreatedb, role.rolcreaterole, database.datdba = role.oid
            FROM pg_roles AS role
            JOIN pg_database AS database ON database.datname = current_database()
            WHERE role.rolname = current_user
            """;
        await using var reader = await command.ExecuteReaderAsync();

        Assert.True(await reader.ReadAsync());
        Assert.False(reader.GetBoolean(0));
        Assert.False(reader.GetBoolean(1));
        Assert.False(reader.GetBoolean(2));
        Assert.True(reader.GetBoolean(3));
    }

    [PostgreSqlFact]
    public async Task JournalEntry_CheckConstraintRejectsBlankTitle_AndCleansUp()
    {
        var userId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        try
        {
            await using var db = new TimeCapsuleDbContextFactory().CreateDbContext([]);
            db.Users.Add(CreateUser(userId, now));
            await db.SaveChangesAsync();

            db.JournalEntries.Add(new JournalEntry
            {
                UserId = userId,
                Title = "   ",
                Content = "Valid body",
                EntryDate = now,
                CreatedAt = now,
                UpdatedAt = now
            });

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            var postgresException = FindPostgresException(exception);
            Assert.NotNull(postgresException);
            Assert.Equal("ck_journal_entries_title_not_empty", postgresException!.ConstraintName);
        }
        finally
        {
            await CleanupUserAsync(userId);
        }
    }

    [PostgreSqlFact]
    public async Task JournalEntry_StaleConcurrentUpdateIsRejected_AndCleansUp()
    {
        var userId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        try
        {
            await using (var seed = new TimeCapsuleDbContextFactory().CreateDbContext([]))
            {
                seed.Users.Add(CreateUser(userId, now));
                seed.JournalEntries.Add(new JournalEntry
                {
                    UserId = userId,
                    Title = "Concurrency test",
                    Content = "Initial",
                    EntryDate = now,
                    CreatedAt = now,
                    UpdatedAt = now
                });
                await seed.SaveChangesAsync();
            }

            await using var firstContext = new TimeCapsuleDbContextFactory().CreateDbContext([]);
            await using var secondContext = new TimeCapsuleDbContextFactory().CreateDbContext([]);
            var first = await firstContext.JournalEntries.SingleAsync(entry => entry.UserId == userId);
            var second = await secondContext.JournalEntries.SingleAsync(entry => entry.UserId == userId);

            first.Content = "First writer";
            first.UpdatedAt = first.UpdatedAt.AddSeconds(1);
            await firstContext.SaveChangesAsync();

            second.Content = "Stale writer";
            second.UpdatedAt = second.UpdatedAt.AddSeconds(2);
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => secondContext.SaveChangesAsync());
        }
        finally
        {
            await CleanupUserAsync(userId);
        }
    }

    private static ApplicationUser CreateUser(Guid id, DateTimeOffset now)
    {
        var email = $"{id:N}@example.test";
        return new ApplicationUser
        {
            Id = id,
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            DisplayName = "PostgreSQL test",
            TimeZoneId = "UTC",
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    private static PostgresException? FindPostgresException(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is PostgresException postgresException)
            {
                return postgresException;
            }
        }

        return null;
    }

    private static async Task CleanupUserAsync(Guid userId)
    {
        await using var cleanup = new TimeCapsuleDbContextFactory().CreateDbContext([]);
        await cleanup.JournalEntries.Where(entry => entry.UserId == userId).ExecuteDeleteAsync();
        await cleanup.Users.Where(user => user.Id == userId).ExecuteDeleteAsync();
    }
}
