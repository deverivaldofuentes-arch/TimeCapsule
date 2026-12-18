using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeCapsule.Models.Entities;

namespace TimeCapsule.Data.Configurations;

/// <summary>
/// Configuración de persistencia para Evidence con restricción XOR entre JournalEntry y Milestone.
/// </summary>
public class EvidenceConfiguration : IEntityTypeConfiguration<Evidence>
{
    /// <summary>
    /// Define los metadatos de archivos privados y restringe su asociación a una entrada
    /// de diario o a un hito, pero no a ambos ni a ninguno.
    /// </summary>
    public void Configure(EntityTypeBuilder<Evidence> builder)
    {
        builder.ToTable("evidences", table =>
        {
            table.HasCheckConstraint(
                "ck_evidences_single_owner_xor",
                "(journal_entry_id IS NOT NULL AND milestone_id IS NULL) OR (journal_entry_id IS NULL AND milestone_id IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_evidences_file_size_positive",
                "file_size > 0");
            table.HasCheckConstraint(
                "ck_evidences_original_file_name_not_empty",
                "length(btrim(original_file_name)) > 0");
            table.HasCheckConstraint(
                "ck_evidences_stored_file_name_not_empty",
                "length(btrim(stored_file_name)) > 0");
            table.HasCheckConstraint(
                "ck_evidences_storage_path_private",
                "length(btrim(storage_path)) > 0 AND storage_path NOT ILIKE '%wwwroot%'");
            table.HasCheckConstraint(
                "ck_evidences_content_type_not_empty",
                "length(btrim(content_type)) > 0");
        });

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id")
            .HasColumnType("integer");

        builder.Property(e => e.JournalEntryId)
            .HasColumnName("journal_entry_id")
            .HasColumnType("integer");

        builder.Property(e => e.MilestoneId)
            .HasColumnName("milestone_id")
            .HasColumnType("integer");

        builder.Property(e => e.OriginalFileName)
            .HasColumnName("original_file_name")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(e => e.StoredFileName)
            .HasColumnName("stored_file_name")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(e => e.StoragePath)
            .HasColumnName("storage_path")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(e => e.ContentType)
            .HasColumnName("content_type")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(e => e.FileSize)
            .HasColumnName("file_size")
            .HasColumnType("bigint")
            .IsRequired();

        builder.Property(e => e.UploadedByUserId)
            .HasColumnName("uploaded_by_user_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasOne(e => e.JournalEntry)
            .WithMany(j => j.Evidences)
            .HasForeignKey(e => e.JournalEntryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Milestone)
            .WithMany(m => m.Evidences)
            .HasForeignKey(e => e.MilestoneId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.UploadedByUser)
            .WithMany(u => u.UploadedEvidences)
            .HasForeignKey(e => e.UploadedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.StoredFileName)
            .IsUnique()
            .HasDatabaseName("ux_evidences_stored_file_name");

        builder.HasIndex(e => e.JournalEntryId)
            .HasFilter("journal_entry_id IS NOT NULL")
            .HasDatabaseName("ix_evidences_journal_entry_id");

        builder.HasIndex(e => e.MilestoneId)
            .HasFilter("milestone_id IS NOT NULL")
            .HasDatabaseName("ix_evidences_milestone_id");

        builder.HasIndex(e => e.UploadedByUserId)
            .HasDatabaseName("ix_evidences_uploaded_by_user_id");
    }
}
