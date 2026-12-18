using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeCapsule.Models.Entities;

namespace TimeCapsule.Data.Configurations;

/// <summary>
/// Configuración de persistencia para Tag con unicidad por usuario basada en nombre normalizado.
/// </summary>
public class TagConfiguration : IEntityTypeConfiguration<Tag>
{
    /// <summary>
    /// Configura etiquetas personales y el nombre normalizado calculado que evita duplicados
    /// por usuario sin distinguir mayúsculas ni espacios externos.
    /// </summary>
    public void Configure(EntityTypeBuilder<Tag> builder)
    {
        builder.ToTable("tags", table =>
        {
            table.HasCheckConstraint(
                "ck_tags_name_not_empty",
                "length(btrim(name)) > 0");
        });

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Id)
            .HasColumnName("id")
            .HasColumnType("integer");

        builder.Property(t => t.UserId)
            .HasColumnName("user_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(t => t.Name)
            .HasColumnName("name")
            .HasMaxLength(60)
            .IsRequired();

        builder.Property(t => t.NormalizedName)
            .HasColumnName("normalized_name")
            .HasMaxLength(60)
            .HasComputedColumnSql("lower(btrim(name))", stored: true)
            .IsRequired();

        builder.Property(t => t.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasOne(t => t.User)
            .WithMany(u => u.Tags)
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(t => new { t.UserId, t.NormalizedName })
            .IsUnique()
            .HasDatabaseName("ux_tags_user_id_normalized_name");
    }
}
