namespace TimeCapsule.Models.Entities;

/// <summary>
/// Etiqueta personal para clasificar entradas del Journal de un usuario.
/// </summary>
public class Tag
{
    public int Id { get; set; }

    public Guid UserId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Nombre normalizado calculado en PostgreSQL (lower(btrim(name))) para garantizar unicidad por usuario.
    /// </summary>
    public string NormalizedName { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public ApplicationUser User { get; set; } = null!;

    public ICollection<JournalEntryTag> JournalEntryTags { get; set; } = new List<JournalEntryTag>();
}
