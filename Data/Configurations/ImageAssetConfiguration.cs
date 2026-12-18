using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeCapsule.Models.Entities;

namespace TimeCapsule.Data.Configurations;

/// <summary>
/// Define el almacenamiento de imágenes procesadas como WebP, incluyendo límites de tamaño
/// y dimensiones para mantener controlados los recursos persistidos.
/// </summary>
public class ImageAssetConfiguration : IEntityTypeConfiguration<ImageAsset>
{
    /// <summary>
    /// Configura los metadatos y bytes de imagen, el propietario y las restricciones admitidas.
    /// </summary>
    public void Configure(EntityTypeBuilder<ImageAsset> builder)
    {
        builder.ToTable("image_assets", table =>
        {
            table.HasCheckConstraint("ck_image_assets_mime_type", "mime_type = 'image/webp'");
            table.HasCheckConstraint("ck_image_assets_extension", "extension = 'webp'");
            table.HasCheckConstraint("ck_image_assets_size", "size_bytes > 0 AND size_bytes <= 5242880");
            table.HasCheckConstraint("ck_image_assets_dimensions", "width > 0 AND height > 0");
            table.HasCheckConstraint("ck_image_assets_max_dimensions", "width <= 4096 AND height <= 4096");
        });

        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(i => i.OwnerUserId).HasColumnName("owner_user_id").HasColumnType("uuid").IsRequired();
        builder.Property(i => i.Kind).HasColumnName("kind").HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(i => i.Content).HasColumnName("content").HasColumnType("bytea").IsRequired();
        builder.Property(i => i.MimeType).HasColumnName("mime_type").HasMaxLength(50).IsRequired();
        builder.Property(i => i.Extension).HasColumnName("extension").HasMaxLength(10).IsRequired();
        builder.Property(i => i.SizeBytes).HasColumnName("size_bytes").HasColumnType("bigint").IsRequired();
        builder.Property(i => i.Width).HasColumnName("width").HasColumnType("integer").IsRequired();
        builder.Property(i => i.Height).HasColumnName("height").HasColumnType("integer").IsRequired();
        builder.Property(i => i.UploadedAt).HasColumnName("uploaded_at").HasColumnType("timestamp with time zone").IsRequired();

        builder.HasOne(i => i.OwnerUser)
            .WithMany(u => u.ImageAssets)
            .HasForeignKey(i => i.OwnerUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(i => new { i.OwnerUserId, i.Kind, i.UploadedAt })
            .HasDatabaseName("ix_image_assets_owner_kind_uploaded");
    }
}
