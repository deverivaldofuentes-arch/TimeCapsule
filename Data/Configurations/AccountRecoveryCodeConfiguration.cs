using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeCapsule.Models.Entities;

namespace TimeCapsule.Data.Configurations;

/// <summary>
/// Configura los códigos de recuperación de un usuario, incluyendo su reserva por solicitud,
/// consumo, revocación y control de concurrencia.
/// </summary>
public sealed class AccountRecoveryCodeConfiguration : IEntityTypeConfiguration<AccountRecoveryCode>
{
    /// <summary>
    /// Define la integridad del estado del código y los índices que respaldan su ciclo de vida.
    /// </summary>
    public void Configure(EntityTypeBuilder<AccountRecoveryCode> builder)
    {
        builder.ToTable("account_recovery_codes", table =>
        {
            table.HasCheckConstraint(
                "ck_account_recovery_codes_hash",
                "length(btrim(code_hash)) > 0");
            table.HasCheckConstraint(
                "ck_account_recovery_codes_state",
                "consumed_at IS NULL OR reserved_by_request_id IS NOT NULL");
        });

        builder.HasKey(code => code.Id);
        builder.Property(code => code.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(code => code.UserId).HasColumnName("user_id").HasColumnType("uuid").IsRequired();
        builder.Property(code => code.CodeHash).HasColumnName("code_hash").HasMaxLength(500).IsRequired();
        builder.Property(code => code.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(code => code.ReservedByRequestId).HasColumnName("reserved_by_request_id").HasColumnType("uuid");
        builder.Property(code => code.ConsumedAt).HasColumnName("consumed_at").HasColumnType("timestamp with time zone");
        builder.Property(code => code.RevokedAt).HasColumnName("revoked_at").HasColumnType("timestamp with time zone");
        builder.Property(code => code.Version).HasColumnName("version").IsConcurrencyToken();

        builder.HasOne(code => code.User)
            .WithMany()
            .HasForeignKey(code => code.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(code => code.ReservedByRequest)
            .WithMany(request => request.RecoveryCodes)
            .HasForeignKey(code => code.ReservedByRequestId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(code => new { code.UserId, code.RevokedAt, code.ConsumedAt })
            .HasDatabaseName("ix_account_recovery_codes_user_state");
        builder.HasIndex(code => code.ReservedByRequestId)
            .IsUnique()
            .HasFilter("reserved_by_request_id IS NOT NULL")
            .HasDatabaseName("ux_account_recovery_codes_reserved_request");
    }
}
