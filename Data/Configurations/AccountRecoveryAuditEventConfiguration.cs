using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeCapsule.Models.Entities;

namespace TimeCapsule.Data.Configurations;

/// <summary>
/// Define la persistencia de los eventos de auditoría de recuperación y sus vínculos
/// con la solicitud, el usuario objetivo y el actor administrativo.
/// </summary>
public class AccountRecoveryAuditEventConfiguration : IEntityTypeConfiguration<AccountRecoveryAuditEvent>
{
    /// <summary>
    /// Mapea los datos auditables, relaciones e índice cronológico por solicitud.
    /// </summary>
    public void Configure(EntityTypeBuilder<AccountRecoveryAuditEvent> builder)
    {
        builder.ToTable("account_recovery_audit_events");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(a => a.RecoveryRequestId).HasColumnName("recovery_request_id").HasColumnType("uuid");
        builder.Property(a => a.TargetUserId).HasColumnName("target_user_id").HasColumnType("uuid");
        builder.Property(a => a.ActorUserId).HasColumnName("actor_user_id").HasColumnType("uuid");
        builder.Property(a => a.Action).HasColumnName("action").HasMaxLength(50).IsRequired();
        builder.Property(a => a.Outcome).HasColumnName("outcome").HasMaxLength(50).IsRequired();
        builder.Property(a => a.OccurredAt).HasColumnName("occurred_at").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(a => a.Details).HasColumnName("details").HasMaxLength(500);
        builder.Property(a => a.IpHash).HasColumnName("ip_hash").HasMaxLength(64);

        builder.HasOne(a => a.RecoveryRequest)
            .WithMany(r => r.AuditEvents)
            .HasForeignKey(a => a.RecoveryRequestId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(a => a.ActorUser)
            .WithMany()
            .HasForeignKey(a => a.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.TargetUser)
            .WithMany()
            .HasForeignKey(a => a.TargetUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => new { a.RecoveryRequestId, a.OccurredAt })
            .HasDatabaseName("ix_account_recovery_audit_request_time");
    }
}
