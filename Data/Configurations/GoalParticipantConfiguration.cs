using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Data.Configurations;

/// <summary>
/// Configura la pertenencia de usuarios a metas y el rol que determina sus permisos.
/// </summary>
public class GoalParticipantConfiguration : IEntityTypeConfiguration<GoalParticipant>
{
    /// <summary>
    /// Mapea la relación meta-usuario y evita registros duplicados para la misma participación.
    /// </summary>
    public void Configure(EntityTypeBuilder<GoalParticipant> builder)
    {
        builder.ToTable("goal_participants", table =>
        {
            table.HasCheckConstraint(
                "ck_goal_participants_role",
                "role IN ('Owner', 'Editor', 'Reader')");
        });

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("id").HasColumnType("integer");
        builder.Property(p => p.GoalId).HasColumnName("goal_id").HasColumnType("integer").IsRequired();
        builder.Property(p => p.UserId).HasColumnName("user_id").HasColumnType("uuid").IsRequired();
        builder.Property(p => p.Role).HasColumnName("role").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(p => p.JoinedAt).HasColumnName("joined_at").HasColumnType("timestamp with time zone").IsRequired();

        builder.HasOne(p => p.Goal)
            .WithMany(g => g.Participants)
            .HasForeignKey(p => p.GoalId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(p => p.User)
            .WithMany(u => u.GoalParticipations)
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => new { p.GoalId, p.UserId })
            .IsUnique()
            .HasDatabaseName("ux_goal_participants_goal_user");
        builder.HasIndex(p => p.UserId)
            .HasDatabaseName("ix_goal_participants_user_id");
    }
}
