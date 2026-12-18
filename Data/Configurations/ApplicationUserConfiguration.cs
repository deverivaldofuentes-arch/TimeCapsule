using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeCapsule.Models.Entities;

namespace TimeCapsule.Data.Configurations;

/// <summary>
/// Configuración de persistencia para la entidad ApplicationUser sobre PostgreSQL.
/// </summary>
public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    /// <summary>
    /// Configura el perfil extendido, sus restricciones y las relaciones con imágenes de usuario.
    /// </summary>
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.ToTable("asp_net_users", table =>
        {
            table.HasCheckConstraint(
                "ck_asp_net_users_display_name_not_empty",
                "length(btrim(display_name)) > 0");
            table.HasCheckConstraint(
                "ck_asp_net_users_time_zone_id_not_empty",
                "length(btrim(time_zone_id)) > 0");
            table.HasCheckConstraint(
                "ck_asp_net_users_updated_after_created",
                "updated_at >= created_at");
        });

        builder.Property(u => u.Id)
            .HasColumnName("id")
            .HasColumnType("uuid");

        builder.Property(u => u.DisplayName)
            .HasColumnName("display_name")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(u => u.FirstName)
            .HasColumnName("first_name")
            .HasMaxLength(80);

        builder.Property(u => u.LastName)
            .HasColumnName("last_name")
            .HasMaxLength(80);

        builder.Property(u => u.ProfileImagePath)
            .HasColumnName("profile_image_path")
            .HasMaxLength(500);

        builder.Property(u => u.TimeZoneId)
            .HasColumnName("time_zone_id")
            .HasMaxLength(100)
            .HasDefaultValue("UTC")
            .IsRequired();

        builder.Property(u => u.PublicProfileEnabled)
            .HasColumnName("public_profile_enabled")
            .HasColumnType("boolean")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(u => u.PublicSlug)
            .HasColumnName("public_slug")
            .HasMaxLength(60);

        builder.Property(u => u.PublicBio)
            .HasColumnName("public_bio")
            .HasMaxLength(280);

        builder.Property(u => u.ProfilePhotoImageId)
            .HasColumnName("profile_photo_image_id")
            .HasColumnType("uuid");

        builder.Property(u => u.ProfileCoverImageId)
            .HasColumnName("profile_cover_image_id")
            .HasColumnType("uuid");

        builder.HasIndex(u => u.PublicSlug)
            .IsUnique()
            .HasFilter("public_slug IS NOT NULL")
            .HasDatabaseName("ux_asp_net_users_public_slug");

        builder.HasOne<ImageAsset>()
            .WithMany()
            .HasForeignKey(u => u.ProfilePhotoImageId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne<ImageAsset>()
            .WithMany()
            .HasForeignKey(u => u.ProfileCoverImageId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Property(u => u.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(u => u.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
    }
}
