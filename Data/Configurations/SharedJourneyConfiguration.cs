using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeCapsule.Models.Entities;

namespace TimeCapsule.Data.Configurations;

/// <summary>
/// Configuración de persistencia para SharedJourney.
/// </summary>
public class SharedJourneyConfiguration : IEntityTypeConfiguration<SharedJourney>
{
    /// <summary>
    /// Configura los viajes compartidos, su propietario y el indicador de archivo.
    /// </summary>
    public void Configure(EntityTypeBuilder<SharedJourney> builder)
    {
        builder.ToTable("shared_journeys", table =>
        {
            table.HasCheckConstraint(
                "ck_shared_journeys_name_not_empty",
                "length(btrim(name)) > 0");
            table.HasCheckConstraint(
                "ck_shared_journeys_updated_after_created",
                "updated_at >= created_at");
        });

        builder.HasKey(j => j.Id);

        builder.Property(j => j.Id)
            .HasColumnName("id")
            .HasColumnType("integer");

        builder.Property(j => j.Name)
            .HasColumnName("name")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(j => j.Description)
            .HasColumnName("description")
            .HasMaxLength(2000);

        builder.Property(j => j.OwnerId)
            .HasColumnName("owner_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(j => j.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(j => j.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(j => j.IsArchived)
            .HasColumnName("is_archived")
            .HasColumnType("boolean")
            .HasDefaultValue(false)
            .IsRequired();

        builder.HasOne(j => j.Owner)
            .WithMany(u => u.OwnedSharedJourneys)
            .HasForeignKey(j => j.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(j => new { j.OwnerId, j.IsArchived })
            .HasDatabaseName("ix_shared_journeys_owner_id_is_archived");
    }
}
