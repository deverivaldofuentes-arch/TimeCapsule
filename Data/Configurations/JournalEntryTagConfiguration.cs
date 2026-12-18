using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeCapsule.Models.Entities;

namespace TimeCapsule.Data.Configurations;

/// <summary>
/// Configuración de persistencia para la tabla de unión JournalEntryTag con clave primaria compuesta.
/// </summary>
public class JournalEntryTagConfiguration : IEntityTypeConfiguration<JournalEntryTag>
{
    /// <summary>
    /// Mapea la tabla de unión con clave compuesta y eliminación en cascada desde entrada o etiqueta.
    /// </summary>
    public void Configure(EntityTypeBuilder<JournalEntryTag> builder)
    {
        builder.ToTable("journal_entry_tags");

        builder.HasKey(jt => new { jt.JournalEntryId, jt.TagId });

        builder.Property(jt => jt.JournalEntryId)
            .HasColumnName("journal_entry_id")
            .HasColumnType("integer")
            .IsRequired();

        builder.Property(jt => jt.TagId)
            .HasColumnName("tag_id")
            .HasColumnType("integer")
            .IsRequired();

        builder.HasOne(jt => jt.JournalEntry)
            .WithMany(j => j.JournalEntryTags)
            .HasForeignKey(jt => jt.JournalEntryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(jt => jt.Tag)
            .WithMany(t => t.JournalEntryTags)
            .HasForeignKey(jt => jt.TagId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(jt => jt.TagId)
            .HasDatabaseName("ix_journal_entry_tags_tag_id");
    }
}
