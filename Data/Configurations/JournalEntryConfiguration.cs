using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeCapsule.Models.Entities;

namespace TimeCapsule.Data.Configurations;

/// <summary>
/// Configuración de persistencia para JournalEntry.
/// </summary>
public class JournalEntryConfiguration : IEntityTypeConfiguration<JournalEntry>
{
    /// <summary>
    /// Configura entradas del diario, sus asociaciones opcionales y controles de integridad
    /// temporal y de contenido.
    /// </summary>
    public void Configure(EntityTypeBuilder<JournalEntry> builder)
    {
        builder.ToTable("journal_entries", table =>
        {
            table.HasTrigger("tr_journal_entries_validate_goal");
            table.HasCheckConstraint(
                "ck_journal_entries_title_not_empty",
                "length(btrim(title)) > 0");
            table.HasCheckConstraint(
                "ck_journal_entries_content_not_empty",
                "length(btrim(content)) > 0");
            table.HasCheckConstraint(
                "ck_journal_entries_updated_after_created",
                "updated_at >= created_at");
        });

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id")
            .HasColumnType("integer");

        builder.Property(e => e.UserId)
            .HasColumnName("user_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(e => e.SharedJourneyId)
            .HasColumnName("shared_journey_id")
            .HasColumnType("integer");

        builder.Property(e => e.GoalId)
            .HasColumnName("goal_id")
            .HasColumnType("integer");

        builder.Property(e => e.MemoryBookId)
            .HasColumnName("memory_book_id")
            .HasColumnType("integer");

        builder.Property(e => e.Title)
            .HasColumnName("title")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(e => e.Content)
            .HasColumnName("content")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(e => e.EntryDate)
            .HasColumnName("entry_date")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(e => e.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone")
            .IsConcurrencyToken()
            .IsRequired();

        builder.HasOne(e => e.User)
            .WithMany(u => u.JournalEntries)
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.SharedJourney)
            .WithMany(j => j.JournalEntries)
            .HasForeignKey(e => e.SharedJourneyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Goal)
            .WithMany(g => g.JournalEntries)
            .HasForeignKey(e => e.GoalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.MemoryBook)
            .WithMany(b => b.Entries)
            .HasForeignKey(e => e.MemoryBookId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => new { e.UserId, e.EntryDate })
            .IsDescending(false, true)
            .HasDatabaseName("ix_journal_entries_user_id_entry_date");

        builder.HasIndex(e => new { e.SharedJourneyId, e.EntryDate })
            .IsDescending(false, true)
            .HasFilter("shared_journey_id IS NOT NULL")
            .HasDatabaseName("ix_journal_entries_shared_journey_id_entry_date");

        builder.HasIndex(e => e.GoalId)
            .HasFilter("goal_id IS NOT NULL")
            .HasDatabaseName("ix_journal_entries_goal_id");
    }
}
