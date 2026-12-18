using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeCapsule.Models.Enums;
using TimeCapsuleEntity = TimeCapsule.Models.Entities.TimeCapsule;

namespace TimeCapsule.Data.Configurations;

/// <summary>
/// Configuración de persistencia para TimeCapsule, reforzando la integridad temporal de apertura en UTC.
/// </summary>
public class TimeCapsuleConfiguration : IEntityTypeConfiguration<TimeCapsuleEntity>
{
    /// <summary>
    /// Configura el contenido, fecha de apertura y estado de las cápsulas, asegurando
    /// la coherencia temporal y sus vínculos con usuarios, metas y viajes.
    /// </summary>
    public void Configure(EntityTypeBuilder<TimeCapsuleEntity> builder)
    {
        builder.ToTable("time_capsules", table =>
        {
            table.HasTrigger("tr_time_capsules_validate_goal");
            table.HasCheckConstraint(
                "ck_time_capsules_title_not_empty",
                "length(btrim(title)) > 0");
            table.HasCheckConstraint(
                "ck_time_capsules_content_not_empty",
                "length(btrim(content)) > 0");
            table.HasCheckConstraint(
                "ck_time_capsules_status",
                "status IN ('Sealed', 'Available', 'Opened')");
            table.HasCheckConstraint(
                "ck_time_capsules_opening_after_created",
                "opening_date >= created_at");
            table.HasCheckConstraint(
                "ck_time_capsules_opened_at_consistency",
                "(status = 'Opened' AND opened_at IS NOT NULL) OR (status <> 'Opened' AND opened_at IS NULL)");
            table.HasCheckConstraint(
                "ck_time_capsules_opened_after_opening_date",
                "opened_at IS NULL OR opened_at >= opening_date");
        });

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .HasColumnName("id")
            .HasColumnType("integer");

        builder.Property(c => c.UserId)
            .HasColumnName("user_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(c => c.SharedJourneyId)
            .HasColumnName("shared_journey_id")
            .HasColumnType("integer");

        builder.Property(c => c.GoalId)
            .HasColumnName("goal_id")
            .HasColumnType("integer");

        builder.Property(c => c.Title)
            .HasColumnName("title")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(c => c.Content)
            .HasColumnName("content")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(c => c.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(c => c.OpeningDate)
            .HasColumnName("opening_date")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(c => c.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(TimeCapsuleStatus.Sealed)
            .HasSentinel((TimeCapsuleStatus)0)
            .IsRequired();

        builder.Property(c => c.OpenedAt)
            .HasColumnName("opened_at")
            .HasColumnType("timestamp with time zone");

        builder.HasOne(c => c.User)
            .WithMany(u => u.TimeCapsules)
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.SharedJourney)
            .WithMany(j => j.TimeCapsules)
            .HasForeignKey(c => c.SharedJourneyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Goal)
            .WithMany(g => g.TimeCapsules)
            .HasForeignKey(c => c.GoalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => new { c.UserId, c.Status, c.OpeningDate })
            .HasDatabaseName("ix_time_capsules_user_id_status_opening_date");

        builder.HasIndex(c => new { c.SharedJourneyId, c.Status })
            .HasFilter("shared_journey_id IS NOT NULL")
            .HasDatabaseName("ix_time_capsules_shared_journey_id_status");

        builder.HasIndex(c => c.GoalId)
            .HasFilter("goal_id IS NOT NULL")
            .HasDatabaseName("ix_time_capsules_goal_id");

        builder.HasIndex(c => c.OpeningDate)
            .HasFilter("status = 'Sealed'")
            .HasDatabaseName("ix_time_capsules_sealed_opening_date");
    }
}
