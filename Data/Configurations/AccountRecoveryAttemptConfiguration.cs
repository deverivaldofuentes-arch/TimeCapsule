using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeCapsule.Models.Entities;

namespace TimeCapsule.Data.Configurations;

/// <summary>
/// Define el esquema de los intentos de recuperación, conservando identificadores e IP como hashes
/// y habilitando consultas temporales para aplicar controles de abuso.
/// </summary>
public class AccountRecoveryAttemptConfiguration : IEntityTypeConfiguration<AccountRecoveryAttempt>
{
    /// <summary>
    /// Configura columnas, restricciones de longitud e índices de consulta de los intentos.
    /// </summary>
    public void Configure(EntityTypeBuilder<AccountRecoveryAttempt> builder)
    {
        builder.ToTable("account_recovery_attempts", table =>
        {
            table.HasCheckConstraint("ck_account_recovery_attempt_identifier_hash", "length(identifier_hash) = 64");
            table.HasCheckConstraint("ck_account_recovery_attempt_ip_hash", "length(ip_hash) = 64");
        });

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(a => a.IdentifierHash).HasColumnName("identifier_hash").HasMaxLength(64).IsRequired();
        builder.Property(a => a.IpHash).HasColumnName("ip_hash").HasMaxLength(64).IsRequired();
        builder.Property(a => a.AttemptedAt).HasColumnName("attempted_at").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(a => a.Outcome).HasColumnName("outcome").HasMaxLength(50).IsRequired();

        builder.HasIndex(a => new { a.IdentifierHash, a.AttemptedAt })
            .HasDatabaseName("ix_account_recovery_attempts_identifier_time");
        builder.HasIndex(a => new { a.IpHash, a.AttemptedAt })
            .HasDatabaseName("ix_account_recovery_attempts_ip_time");
    }
}
