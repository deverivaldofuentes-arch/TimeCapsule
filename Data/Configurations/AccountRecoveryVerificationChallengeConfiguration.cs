using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeCapsule.Models.Entities;

namespace TimeCapsule.Data.Configurations;

/// <summary>
/// Configura los desafíos de verificación telefónica asociados a solicitudes de recuperación,
/// incluidos vencimiento, intentos fallidos y registro de emisión y entrega.
/// </summary>
public sealed class AccountRecoveryVerificationChallengeConfiguration
    : IEntityTypeConfiguration<AccountRecoveryVerificationChallenge>
{
    /// <summary>
    /// Define restricciones del desafío y garantiza un único desafío activo por solicitud.
    /// </summary>
    public void Configure(EntityTypeBuilder<AccountRecoveryVerificationChallenge> builder)
    {
        builder.ToTable("account_recovery_verification_challenges", table =>
        {
            table.HasCheckConstraint(
                "ck_recovery_verification_code_hash",
                "length(btrim(code_hash)) > 0");
            table.HasCheckConstraint(
                "ck_recovery_verification_failed_attempts",
                "failed_attempts BETWEEN 0 AND 5");
            table.HasCheckConstraint(
                "ck_recovery_verification_expiration",
                "expires_at > created_at");
        });

        builder.HasKey(challenge => challenge.Id);
        builder.Property(challenge => challenge.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(challenge => challenge.RecoveryRequestId)
            .HasColumnName("recovery_request_id")
            .HasColumnType("uuid")
            .IsRequired();
        builder.Property(challenge => challenge.CodeHash)
            .HasColumnName("code_hash")
            .HasMaxLength(500)
            .IsRequired();
        builder.Property(challenge => challenge.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.Property(challenge => challenge.ExpiresAt)
            .HasColumnName("expires_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.Property(challenge => challenge.FailedAttempts)
            .HasColumnName("failed_attempts")
            .IsRequired();
        builder.Property(challenge => challenge.ConsumedAt)
            .HasColumnName("consumed_at")
            .HasColumnType("timestamp with time zone");
        builder.Property(challenge => challenge.RevokedAt)
            .HasColumnName("revoked_at")
            .HasColumnType("timestamp with time zone");
        builder.Property(challenge => challenge.CreatedByAdminUserId)
            .HasColumnName("created_by_admin_user_id")
            .HasColumnType("uuid");
        builder.Property(challenge => challenge.DeliveredAt)
            .HasColumnName("delivered_at")
            .HasColumnType("timestamp with time zone");
        builder.Property(challenge => challenge.DeliveredByAdminUserId)
            .HasColumnName("delivered_by_admin_user_id")
            .HasColumnType("uuid");
        builder.Property(challenge => challenge.Version)
            .HasColumnName("version")
            .IsConcurrencyToken();

        builder.HasOne(challenge => challenge.RecoveryRequest)
            .WithMany(request => request.VerificationChallenges)
            .HasForeignKey(challenge => challenge.RecoveryRequestId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(challenge => challenge.CreatedByAdminUser)
            .WithMany()
            .HasForeignKey(challenge => challenge.CreatedByAdminUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(challenge => challenge.DeliveredByAdminUser)
            .WithMany()
            .HasForeignKey(challenge => challenge.DeliveredByAdminUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(challenge => new { challenge.RecoveryRequestId, challenge.CreatedAt })
            .HasDatabaseName("ix_recovery_verification_request_created");
        builder.HasIndex(challenge => challenge.RecoveryRequestId)
            .IsUnique()
            .HasFilter("consumed_at IS NULL AND revoked_at IS NULL")
            .HasDatabaseName("ux_recovery_verification_active_request");
    }
}
