using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeCapsule.Models.Entities;

namespace TimeCapsule.Data.Configurations;

/// <summary>
/// Configura álbumes personales de recuerdos, sus portadas opcionales y su estado de archivo.
/// </summary>
public class MemoryBookConfiguration : IEntityTypeConfiguration<MemoryBook>
{
    /// <summary>
    /// Define límites y relaciones del álbum, incluida la conservación cuando se elimina su portada.
    /// </summary>
    public void Configure(EntityTypeBuilder<MemoryBook> builder)
    {
        builder.ToTable("memory_books", table =>
        {
            table.HasCheckConstraint("ck_memory_books_title", "length(btrim(title)) BETWEEN 2 AND 150");
            table.HasCheckConstraint("ck_memory_books_status", "status IN ('Active', 'Archived')");
            table.HasCheckConstraint("ck_memory_books_updated", "updated_at >= created_at");
        });

        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).HasColumnName("id").HasColumnType("integer");
        builder.Property(b => b.OwnerId).HasColumnName("owner_id").HasColumnType("uuid").IsRequired();
        builder.Property(b => b.Title).HasColumnName("title").HasMaxLength(150).IsRequired();
        builder.Property(b => b.Description).HasColumnName("description").HasMaxLength(2000);
        builder.Property(b => b.CoverImageId).HasColumnName("cover_image_id").HasColumnType("uuid");
        builder.Property(b => b.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(b => b.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(b => b.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp with time zone").IsRequired();

        builder.HasOne(b => b.Owner)
            .WithMany(u => u.MemoryBooks)
            .HasForeignKey(b => b.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.CoverImage)
            .WithMany()
            .HasForeignKey(b => b.CoverImageId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(b => new { b.OwnerId, b.Status })
            .HasDatabaseName("ix_memory_books_owner_status");
    }
}
