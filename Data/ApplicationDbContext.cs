using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using TimeCapsule.Models.Entities;
using TimeCapsuleEntity = TimeCapsule.Models.Entities.TimeCapsule;

namespace TimeCapsule.Data;

/// <summary>
/// Contexto principal de Entity Framework Core para TimeCapsule integrado con ASP.NET Core Identity sobre PostgreSQL.
/// </summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<SharedJourney> SharedJourneys => Set<SharedJourney>();

    public DbSet<SharedJourneyMember> SharedJourneyMembers => Set<SharedJourneyMember>();

    public DbSet<Goal> Goals => Set<Goal>();

    public DbSet<Milestone> Milestones => Set<Milestone>();

    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();

    public DbSet<TimeCapsuleEntity> TimeCapsules => Set<TimeCapsuleEntity>();

    public DbSet<Evidence> Evidences => Set<Evidence>();

    public DbSet<TimeCapsuleAttachment> TimeCapsuleAttachments => Set<TimeCapsuleAttachment>();

    public DbSet<Invitation> Invitations => Set<Invitation>();

    public DbSet<Tag> Tags => Set<Tag>();

    public DbSet<JournalEntryTag> JournalEntryTags => Set<JournalEntryTag>();

    public DbSet<AccountRecoveryRequest> AccountRecoveryRequests => Set<AccountRecoveryRequest>();

    public DbSet<AccountRecoveryCode> AccountRecoveryCodes => Set<AccountRecoveryCode>();

    public DbSet<AccountRecoveryAttempt> AccountRecoveryAttempts => Set<AccountRecoveryAttempt>();

    public DbSet<AccountRecoveryAuditEvent> AccountRecoveryAuditEvents => Set<AccountRecoveryAuditEvent>();

    public DbSet<AccountRecoveryVerificationChallenge> AccountRecoveryVerificationChallenges =>
        Set<AccountRecoveryVerificationChallenge>();

    public DbSet<GoalParticipant> GoalParticipants => Set<GoalParticipant>();

    public DbSet<GoalInvitation> GoalInvitations => Set<GoalInvitation>();

    public DbSet<MemoryBook> MemoryBooks => Set<MemoryBook>();

    public DbSet<ImageAsset> ImageAssets => Set<ImageAsset>();

    /// <summary>
    /// Registra las configuraciones relacionales declaradas en el ensamblado y aplica
    /// la convención snake_case necesaria para los nombres de Identity en PostgreSQL.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        NormalizeRelationalNamesToSnakeCase(builder);
    }

    /// <summary>
    /// Normaliza a snake_case los nombres de tabla y columna de Identity, además
    /// de los nombres de claves, relaciones e índices del modelo.
    /// </summary>
    private static void NormalizeRelationalNamesToSnakeCase(ModelBuilder builder)
    {
        foreach (var entity in builder.Model.GetEntityTypes())
        {
            var tableName = entity.GetTableName();
            if (tableName is null)
            {
                continue;
            }

            if (tableName.StartsWith("AspNet", StringComparison.Ordinal))
            {
                tableName = ToSnakeCase(tableName);
                entity.SetTableName(tableName);
            }

            var storeObject = StoreObjectIdentifier.Table(tableName, entity.GetSchema());

            if (tableName.StartsWith("asp_net_", StringComparison.Ordinal))
            {
                foreach (var property in entity.GetProperties())
                {
                    var columnName = property.GetColumnName(storeObject);
                    if (columnName is not null)
                    {
                        property.SetColumnName(ToSnakeCase(columnName));
                    }
                }
            }

            foreach (var key in entity.GetKeys())
            {
                var keyName = key.GetName();
                if (keyName is not null)
                {
                    key.SetName(ToSnakeCase(keyName));
                }
            }

            foreach (var foreignKey in entity.GetForeignKeys())
            {
                var fkName = foreignKey.GetConstraintName();
                if (fkName is not null)
                {
                    foreignKey.SetConstraintName(ToSnakeCase(fkName));
                }
            }

            foreach (var index in entity.GetIndexes())
            {
                var indexName = index.GetDatabaseName();
                if (indexName is not null)
                {
                    index.SetDatabaseName(ToSnakeCase(indexName));
                }
            }
        }
    }

    /// <summary>
    /// Convierte una cadena PascalCase o camelCase a snake_case sin alterar separadores existentes.
    /// </summary>
    private static string ToSnakeCase(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }

        var sb = new StringBuilder(input.Length + 8);
        for (var i = 0; i < input.Length; i++)
        {
            var c = input[i];
            if (char.IsUpper(c))
            {
                if (i > 0 && input[i - 1] != '_' &&
                    (char.IsLower(input[i - 1]) || (i + 1 < input.Length && char.IsLower(input[i + 1]))))
                {
                    sb.Append('_');
                }

                sb.Append(char.ToLowerInvariant(c));
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }
}
