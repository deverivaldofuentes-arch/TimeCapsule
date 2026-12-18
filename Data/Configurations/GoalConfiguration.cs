using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Data.Configurations;

/// <summary>
/// Configuración de persistencia para Goal.
/// </summary>
public class GoalConfiguration : IEntityTypeConfiguration<Goal>
{
    /// <summary>
    /// Mapea metas, estados y progreso, y garantiza coherencia entre fechas, finalización
    /// y relaciones con propietario y viaje compartido.
    /// </summary>
    public void Configure(EntityTypeBuilder<Goal> builder)
    {
        builder.ToTable("goals", table =>
        {
            table.HasCheckConstraint(
                "ck_goals_title_not_empty",
                "length(btrim(title)) > 0");
            table.HasCheckConstraint(
                "ck_goals_progress_range",
                "progress >= 0 AND progress <= 100");
            table.HasCheckConstraint(
                "ck_goals_status",
                "status IN ('Active', 'Paused', 'Completed')");
            table.HasCheckConstraint(
                "ck_goals_progress_mode",
                "progress_mode IN ('Manual', 'Automatic')");
            table.HasCheckConstraint(
                "ck_goals_target_date_after_start",
                "target_date IS NULL OR target_date >= start_date");
            table.HasCheckConstraint(
                "ck_goals_completed_at_consistency",
                "(status = 'Completed' AND completed_at IS NOT NULL) OR (status <> 'Completed' AND completed_at IS NULL)");
            table.HasCheckConstraint(
                "ck_goals_completed_progress_100",
                "status <> 'Completed' OR progress = 100");
            table.HasCheckConstraint(
                "ck_goals_updated_after_created",
                "updated_at >= created_at");
        });

        builder.HasKey(g => g.Id);

        builder.Property(g => g.Id)
            .HasColumnName("id")
            .HasColumnType("integer");

        builder.Property(g => g.Title)
            .HasColumnName("title")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(g => g.Description)
            .HasColumnName("description")
            .HasMaxLength(4000);

        builder.Property(g => g.OwnerId)
            .HasColumnName("owner_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(g => g.SharedJourneyId)
            .HasColumnName("shared_journey_id")
            .HasColumnType("integer");

        builder.Property(g => g.StartDate)
            .HasColumnName("start_date")
            .HasColumnType("date")
            .IsRequired();

        builder.Property(g => g.TargetDate)
            .HasColumnName("target_date")
            .HasColumnType("date");

        builder.Property(g => g.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(GoalStatus.Active)
            .HasSentinel((GoalStatus)0)
            .IsRequired();

        builder.Property(g => g.ProgressMode)
            .HasColumnName("progress_mode")
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(GoalProgressMode.Manual)
            .HasSentinel((GoalProgressMode)0)
            .IsRequired();

        builder.Property(g => g.Progress)
            .HasColumnName("progress")
            .HasColumnType("integer")
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(g => g.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(g => g.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone")
            .IsConcurrencyToken()
            .IsRequired();

        builder.Property(g => g.CompletedAt)
            .HasColumnName("completed_at")
            .HasColumnType("timestamp with time zone");

        builder.HasOne(g => g.Owner)
            .WithMany(u => u.OwnedGoals)
            .HasForeignKey(g => g.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(g => g.SharedJourney)
            .WithMany(j => j.Goals)
            .HasForeignKey(g => g.SharedJourneyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(g => new { g.OwnerId, g.Status })
            .HasDatabaseName("ix_goals_owner_id_status");

        builder.HasIndex(g => new { g.SharedJourneyId, g.Status })
            .HasFilter("shared_journey_id IS NOT NULL")
            .HasDatabaseName("ix_goals_shared_journey_id_status");
    }
}
