using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Data.Configurations;

/// <summary>
/// Configura solicitudes de recuperación y renovación de códigos, incluidos sus estados,
/// autorizaciones temporales, datos de entrega y referencias a los usuarios implicados.
/// </summary>
public class AccountRecoveryRequestConfiguration : IEntityTypeConfiguration<AccountRecoveryRequest>
{
    /// <summary>
    /// Mapea la solicitud y aplica restricciones de consistencia sobre estados, hashes y tokens.
    /// </summary>
    public void Configure(EntityTypeBuilder<AccountRecoveryRequest> builder)
    {
        builder.ToTable("account_recovery_requests", table =>
        {
            table.HasCheckConstraint(
                "ck_account_recovery_identifier_hash",
                "length(btrim(identifier_hash)) = 64");
            table.HasCheckConstraint(
                "ck_account_recovery_request_kind",
                "request_kind IN ('PasswordRecovery', 'RecoveryCodeRenewal')");
            table.HasCheckConstraint(
                "ck_account_recovery_status",
                "status IN ('Pending', 'Approved', 'Rejected', 'Expired', 'Used', 'Cancelled', 'ManualReview')");
            table.HasCheckConstraint(
                "ck_account_recovery_whatsapp_status",
                "whatsapp_delivery_status IN ('Pending', 'Sent', 'Failed')");
            table.HasCheckConstraint(
                "ck_account_recovery_token_hash",
                "token_hash IS NULL OR length(token_hash) = 64");
            table.HasCheckConstraint(
                "ck_account_recovery_password_reset_authorization_hash",
                "password_reset_authorization_hash IS NULL OR length(password_reset_authorization_hash) = 64");
            table.HasCheckConstraint(
                "ck_account_recovery_password_reset_authorization_pair",
                "(password_reset_authorization_hash IS NULL) = (password_reset_authorization_expires_at IS NULL)");
            table.HasCheckConstraint(
                "ck_account_recovery_used_consistency",
                "(status = 'Used' AND token_used_at IS NOT NULL) OR (status <> 'Used' AND token_used_at IS NULL)");
        });

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(r => r.RequestedUserId).HasColumnName("requested_user_id").HasColumnType("uuid");
        builder.Property(r => r.IdentifierHash).HasColumnName("identifier_hash").HasMaxLength(64).IsRequired();
        builder.Property(r => r.RequestKind).HasColumnName("request_kind").HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(r => r.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(r => r.RequestedAt).HasColumnName("requested_at").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(r => r.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(r => r.AssignedAdminUserId).HasColumnName("assigned_admin_user_id").HasColumnType("uuid");
        builder.Property(r => r.ReviewedByAdminUserId).HasColumnName("reviewed_by_admin_user_id").HasColumnType("uuid");
        builder.Property(r => r.ApprovedAt).HasColumnName("approved_at").HasColumnType("timestamp with time zone");
        builder.Property(r => r.RejectedAt).HasColumnName("rejected_at").HasColumnType("timestamp with time zone");
        builder.Property(r => r.RejectionReason).HasColumnName("rejection_reason").HasMaxLength(500);
        builder.Property(r => r.ReviewJustification).HasColumnName("review_justification").HasMaxLength(500);
        builder.Property(r => r.TokenHash).HasColumnName("token_hash").HasMaxLength(64);
        builder.Property(r => r.TokenExpiresAt).HasColumnName("token_expires_at").HasColumnType("timestamp with time zone");
        builder.Property(r => r.TokenUsedAt).HasColumnName("token_used_at").HasColumnType("timestamp with time zone");
        builder.Property(r => r.PasswordResetAuthorizationHash)
            .HasColumnName("password_reset_authorization_hash")
            .HasMaxLength(64);
        builder.Property(r => r.PasswordResetAuthorizationExpiresAt)
            .HasColumnName("password_reset_authorization_expires_at")
            .HasColumnType("timestamp with time zone");
        builder.Property(r => r.PhoneProofVerifiedAt).HasColumnName("phone_proof_verified_at").HasColumnType("timestamp with time zone");
        builder.Property(r => r.Version).HasColumnName("version").IsConcurrencyToken();
        builder.Property(r => r.WhatsAppDeliveryStatus).HasColumnName("whatsapp_delivery_status").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(r => r.WhatsAppSentAt).HasColumnName("whatsapp_sent_at").HasColumnType("timestamp with time zone");
        builder.Property(r => r.WhatsAppProviderMessageId).HasColumnName("whatsapp_provider_message_id").HasMaxLength(200);
        builder.Property(r => r.WhatsAppFailureCode).HasColumnName("whatsapp_failure_code").HasMaxLength(100);
        builder.Property(r => r.WhatsAppFailureMessage).HasColumnName("whatsapp_failure_message").HasMaxLength(500);

        builder.HasOne(r => r.RequestedUser)
            .WithMany()
            .HasForeignKey(r => r.RequestedUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.AssignedAdminUser)
            .WithMany()
            .HasForeignKey(r => r.AssignedAdminUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.ReviewedByAdminUser)
            .WithMany()
            .HasForeignKey(r => r.ReviewedByAdminUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.Status, r.RequestedAt })
            .HasDatabaseName("ix_account_recovery_requests_status_requested");
        builder.HasIndex(r => r.RequestedUserId)
            .HasDatabaseName("ix_account_recovery_requests_requested_user");
        builder.HasIndex(r => r.TokenHash)
            .IsUnique()
            .HasFilter("token_hash IS NOT NULL")
            .HasDatabaseName("ux_account_recovery_requests_token_hash");
        builder.HasIndex(r => r.PasswordResetAuthorizationHash)
            .IsUnique()
            .HasFilter("password_reset_authorization_hash IS NOT NULL")
            .HasDatabaseName("ux_account_recovery_requests_password_reset_authorization_hash");
    }
}
