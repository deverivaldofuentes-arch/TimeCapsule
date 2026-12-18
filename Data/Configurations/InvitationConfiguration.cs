using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Data.Configurations;

/// <summary>
/// Configuración de persistencia para Invitation.
/// </summary>
public class InvitationConfiguration : IEntityTypeConfiguration<Invitation>
{
    /// <summary>
    /// Mapea invitaciones a viajes compartidos y aplica consistencia de estado, expiración,
    /// destinatario y token de aceptación.
    /// </summary>
    public void Configure(EntityTypeBuilder<Invitation> builder)
    {
        builder.ToTable("invitations", table =>
        {
            table.HasCheckConstraint(
                "ck_invitations_invited_email_normalized",
                "length(btrim(invited_email)) > 0 AND invited_email = lower(btrim(invited_email))");
            table.HasCheckConstraint(
                "ck_invitations_role",
                "role IN ('Editor', 'Reader')");
            table.HasCheckConstraint(
                "ck_invitations_status",
                "status IN ('Pending', 'Accepted', 'Rejected', 'Revoked', 'Expired')");
            table.HasCheckConstraint(
                "ck_invitations_accepted_at_consistency",
                "(status = 'Accepted' AND accepted_at IS NOT NULL) OR (status <> 'Accepted' AND accepted_at IS NULL)");
            table.HasCheckConstraint(
                "ck_invitations_expires_after_created",
                "expires_at IS NULL OR expires_at > created_at");
            table.HasCheckConstraint(
                "ck_invitations_token_hash_valid",
                "(status <> 'Pending' OR invited_user_id IS NOT NULL OR token_hash IS NOT NULL) AND (token_hash IS NULL OR length(btrim(token_hash)) > 0)");
            table.HasCheckConstraint(
                "ck_invitations_no_self_invite",
                "invited_user_id IS NULL OR invited_user_id <> invited_by_user_id");
        });

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Id)
            .HasColumnName("id")
            .HasColumnType("integer");

        builder.Property(i => i.SharedJourneyId)
            .HasColumnName("shared_journey_id")
            .HasColumnType("integer")
            .IsRequired();

        builder.Property(i => i.InvitedByUserId)
            .HasColumnName("invited_by_user_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(i => i.InvitedEmail)
            .HasColumnName("invited_email")
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(i => i.InvitedUserId)
            .HasColumnName("invited_user_id")
            .HasColumnType("uuid");

        builder.Property(i => i.Role)
            .HasColumnName("role")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(i => i.TokenHash)
            .HasColumnName("token_hash")
            .HasMaxLength(128);

        builder.Property(i => i.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(InvitationStatus.Pending)
            .HasSentinel((InvitationStatus)0)
            .IsRequired();

        builder.Property(i => i.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(i => i.ExpiresAt)
            .HasColumnName("expires_at")
            .HasColumnType("timestamp with time zone");

        builder.Property(i => i.AcceptedAt)
            .HasColumnName("accepted_at")
            .HasColumnType("timestamp with time zone");

        builder.HasOne(i => i.SharedJourney)
            .WithMany(j => j.Invitations)
            .HasForeignKey(i => i.SharedJourneyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.InvitedByUser)
            .WithMany(u => u.SentInvitations)
            .HasForeignKey(i => i.InvitedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.InvitedUser)
            .WithMany(u => u.ReceivedInvitations)
            .HasForeignKey(i => i.InvitedUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(i => new { i.SharedJourneyId, i.Status })
            .HasDatabaseName("ix_invitations_shared_journey_id_status");

        builder.HasIndex(i => i.InvitedByUserId)
            .HasDatabaseName("ix_invitations_invited_by_user_id");

        builder.HasIndex(i => new { i.InvitedUserId, i.Status })
            .HasFilter("invited_user_id IS NOT NULL")
            .HasDatabaseName("ix_invitations_invited_user_id_status");

        builder.HasIndex(i => i.InvitedEmail)
            .HasDatabaseName("ix_invitations_invited_email");

        builder.HasIndex(i => i.TokenHash)
            .IsUnique()
            .HasFilter("token_hash IS NOT NULL")
            .HasDatabaseName("ux_invitations_token_hash");

        builder.HasIndex(i => new { i.SharedJourneyId, i.InvitedEmail })
            .IsUnique()
            .HasFilter("status = 'Pending'")
            .HasDatabaseName("ux_invitations_pending_journey_email");
    }
}
