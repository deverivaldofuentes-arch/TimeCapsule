using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeCapsule.Models.Entities;

namespace TimeCapsule.Data.Configurations;

/// <summary>
/// Configuración de persistencia para TimeCapsuleAttachment.
/// </summary>
public class TimeCapsuleAttachmentConfiguration : IEntityTypeConfiguration<TimeCapsuleAttachment>
{
    /// <summary>
    /// Define metadatos de archivos privados asociados a cápsulas y los controles de integridad
    /// que impiden rutas públicas o nombres duplicados.
    /// </summary>
    public void Configure(EntityTypeBuilder<TimeCapsuleAttachment> builder)
    {
        builder.ToTable("time_capsule_attachments", table =>
        {
            table.HasCheckConstraint(
                "ck_time_capsule_attachments_file_size_positive",
                "file_size > 0");
            table.HasCheckConstraint(
                "ck_time_capsule_attachments_original_file_name_not_empty",
                "length(btrim(original_file_name)) > 0");
            table.HasCheckConstraint(
                "ck_time_capsule_attachments_stored_file_name_not_empty",
                "length(btrim(stored_file_name)) > 0");
            table.HasCheckConstraint(
                "ck_time_capsule_attachments_storage_path_private",
                "length(btrim(storage_path)) > 0 AND storage_path NOT ILIKE '%wwwroot%'");
            table.HasCheckConstraint(
                "ck_time_capsule_attachments_content_type_not_empty",
                "length(btrim(content_type)) > 0");
        });

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .HasColumnName("id")
            .HasColumnType("integer");

        builder.Property(a => a.TimeCapsuleId)
            .HasColumnName("time_capsule_id")
            .HasColumnType("integer")
            .IsRequired();

        builder.Property(a => a.OriginalFileName)
            .HasColumnName("original_file_name")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(a => a.StoredFileName)
            .HasColumnName("stored_file_name")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(a => a.StoragePath)
            .HasColumnName("storage_path")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(a => a.ContentType)
            .HasColumnName("content_type")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(a => a.FileSize)
            .HasColumnName("file_size")
            .HasColumnType("bigint")
            .IsRequired();

        builder.Property(a => a.UploadedByUserId)
            .HasColumnName("uploaded_by_user_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(a => a.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasOne(a => a.TimeCapsule)
            .WithMany(c => c.Attachments)
            .HasForeignKey(a => a.TimeCapsuleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.UploadedByUser)
            .WithMany(u => u.UploadedTimeCapsuleAttachments)
            .HasForeignKey(a => a.UploadedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => a.StoredFileName)
            .IsUnique()
            .HasDatabaseName("ux_time_capsule_attachments_stored_file_name");

        builder.HasIndex(a => a.TimeCapsuleId)
            .HasDatabaseName("ix_time_capsule_attachments_time_capsule_id");

        builder.HasIndex(a => a.UploadedByUserId)
            .HasDatabaseName("ix_time_capsule_attachments_uploaded_by_user_id");
    }
}
