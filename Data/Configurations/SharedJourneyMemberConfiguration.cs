using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeCapsule.Models.Entities;

namespace TimeCapsule.Data.Configurations;

/// <summary>
/// Configuración de persistencia para SharedJourneyMember, garantizando unicidad de miembro y propietario único.
/// </summary>
public class SharedJourneyMemberConfiguration : IEntityTypeConfiguration<SharedJourneyMember>
{
    /// <summary>
    /// Configura los miembros y roles de un viaje, garantizando unicidad de usuario
    /// y un único miembro con rol de propietario.
    /// </summary>
    public void Configure(EntityTypeBuilder<SharedJourneyMember> builder)
    {
        builder.ToTable("shared_journey_members", table =>
        {
            table.HasCheckConstraint(
                "ck_shared_journey_members_role",
                "role IN ('Owner', 'Editor', 'Reader')");
        });

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Id)
            .HasColumnName("id")
            .HasColumnType("integer");

        builder.Property(m => m.SharedJourneyId)
            .HasColumnName("shared_journey_id")
            .HasColumnType("integer")
            .IsRequired();

        builder.Property(m => m.UserId)
            .HasColumnName("user_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(m => m.Role)
            .HasColumnName("role")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(m => m.JoinedAt)
            .HasColumnName("joined_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasOne(m => m.SharedJourney)
            .WithMany(j => j.Members)
            .HasForeignKey(m => m.SharedJourneyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.User)
            .WithMany(u => u.SharedJourneyMemberships)
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => new { m.SharedJourneyId, m.UserId })
            .IsUnique()
            .HasDatabaseName("ux_shared_journey_members_journey_user");

        builder.HasIndex(m => m.SharedJourneyId)
            .IsUnique()
            .HasFilter("role = 'Owner'")
            .HasDatabaseName("ux_shared_journey_members_single_owner");

        builder.HasIndex(m => m.UserId)
            .HasDatabaseName("ix_shared_journey_members_user_id");
    }
}
