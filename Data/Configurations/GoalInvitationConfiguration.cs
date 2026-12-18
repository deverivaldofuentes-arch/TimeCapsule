using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Data.Configurations;

/// <summary>
/// Configura las invitaciones para colaborar en metas, con roles, estados, vencimiento
/// y unicidad de invitación pendiente por usuario y meta.
/// </summary>
public class GoalInvitationConfiguration : IEntityTypeConfiguration<GoalInvitation>
{
    /// <summary>
    /// Define las restricciones de la invitación, sus relaciones e índices de búsqueda.
    /// </summary>
    public void Configure(EntityTypeBuilder<GoalInvitation> builder)
    {
        builder.ToTable("goal_invitations", table =>
        {
            table.HasCheckConstraint(
                "ck_goal_invitations_role",
                "role IN ('Editor', 'Reader')");
            table.HasCheckConstraint(
                "ck_goal_invitations_status",
                "status IN ('Pending', 'Accepted', 'Rejected', 'Revoked', 'Expired')");
            table.HasCheckConstraint(
                "ck_goal_invitations_expiry",
                "expires_at > created_at");
            table.HasCheckConstraint(
                "ck_goal_invitations_no_self",
                "invited_user_id <> invited_by_user_id");
        });

        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(i => i.GoalId).HasColumnName("goal_id").HasColumnType("integer").IsRequired();
        builder.Property(i => i.InvitedByUserId).HasColumnName("invited_by_user_id").HasColumnType("uuid").IsRequired();
        builder.Property(i => i.InvitedUserId).HasColumnName("invited_user_id").HasColumnType("uuid").IsRequired();
        builder.Property(i => i.Role).HasColumnName("role").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(i => i.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(i => i.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(i => i.ExpiresAt).HasColumnName("expires_at").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(i => i.RespondedAt).HasColumnName("responded_at").HasColumnType("timestamp with time zone");

        builder.HasOne(i => i.Goal)
            .WithMany(g => g.Invitations)
            .HasForeignKey(i => i.GoalId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(i => i.InvitedByUser)
            .WithMany(u => u.SentGoalInvitations)
            .HasForeignKey(i => i.InvitedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.InvitedUser)
            .WithMany(u => u.ReceivedGoalInvitations)
            .HasForeignKey(i => i.InvitedUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(i => new { i.GoalId, i.InvitedUserId, i.Status })
            .HasDatabaseName("ix_goal_invitations_goal_user_status");
        builder.HasIndex(i => new { i.InvitedUserId, i.Status })
            .HasDatabaseName("ix_goal_invitations_invited_user_status");
        builder.HasIndex(i => new { i.GoalId, i.InvitedUserId })
            .IsUnique()
            .HasFilter("status = 'Pending'")
            .HasDatabaseName("ux_goal_invitations_pending_goal_user");
    }
}
