using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Data.Configurations;

/// <summary>
/// Configuración de persistencia para Milestone.
/// </summary>
public class MilestoneConfiguration : IEntityTypeConfiguration<Milestone>
{
    /// <summary>
    /// Mapea hitos de metas y restringe la coherencia entre su estado y la fecha de finalización.
    /// </summary>
    public void Configure(EntityTypeBuilder<Milestone> builder)
    {
        builder.ToTable("milestones", table =>
        {
            table.HasCheckConstraint(
                "ck_milestones_title_not_empty",
                "length(btrim(title)) > 0");
            table.HasCheckConstraint(
                "ck_milestones_status",
                "status IN ('Pending', 'InProgress', 'Completed')");
            table.HasCheckConstraint(
                "ck_milestones_completed_at_consistency",
                "(status = 'Completed' AND completed_at IS NOT NULL) OR (status <> 'Completed' AND completed_at IS NULL)");
            table.HasCheckConstraint(
                "ck_milestones_updated_after_created",
                "updated_at >= created_at");
        });

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Id)
            .HasColumnName("id")
            .HasColumnType("integer");

        builder.Property(m => m.GoalId)
            .HasColumnName("goal_id")
            .HasColumnType("integer")
            .IsRequired();

        builder.Property(m => m.Title)
            .HasColumnName("title")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(m => m.Description)
            .HasColumnName("description")
            .HasMaxLength(2000);

        builder.Property(m => m.DueDate)
            .HasColumnName("due_date")
            .HasColumnType("date");

        builder.Property(m => m.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(MilestoneStatus.Pending)
            .HasSentinel((MilestoneStatus)0)
            .IsRequired();

        builder.Property(m => m.CompletedAt)
            .HasColumnName("completed_at")
            .HasColumnType("timestamp with time zone");

        builder.Property(m => m.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(m => m.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone")
            .IsConcurrencyToken()
            .IsRequired();

        builder.HasOne(m => m.Goal)
            .WithMany(g => g.Milestones)
            .HasForeignKey(m => m.GoalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => new { m.GoalId, m.Status })
            .HasDatabaseName("ix_milestones_goal_id_status");

        builder.HasIndex(m => new { m.GoalId, m.DueDate })
            .HasDatabaseName("ix_milestones_goal_id_due_date");
    }
}
