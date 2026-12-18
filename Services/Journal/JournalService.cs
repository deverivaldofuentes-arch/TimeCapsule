using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.Journal;
using TimeCapsule.Services.Time;

namespace TimeCapsule.Services.Journal;

/// <summary>
/// Servicio de aplicación que implementa la lógica del dominio representado por JournalService. Coordina consultas y persistencia mediante las dependencias inyectadas y prepara resultados para los controladores.
/// </summary>
public sealed class JournalService : IJournalService
{
    private const int PageSize = 20;
    private const int MaxPage = 5000;

    private readonly ApplicationDbContext _db;
    private readonly ILogger<JournalService> _logger;

    /// <summary>
    /// Ejecuta la operación JournalService con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="db">Entrada utilizada por JournalService.</param>
    /// <param name="logger">Entrada utilizada por JournalService.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public JournalService(ApplicationDbContext db, ILogger<JournalService> logger)
    {
        _db = db;
        _logger = logger;
    }

    /// <summary>
    /// Ejecuta la operación GetIndexAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="userId">Entrada utilizada por GetIndexAsync.</param>
    /// <param name="search">Entrada utilizada por GetIndexAsync.</param>
    /// <param name="tag">Entrada utilizada por GetIndexAsync.</param>
    /// <param name="page">Entrada utilizada por GetIndexAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetIndexAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    /// <summary>
    /// Ejecuta la operación GetIndexAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="userId">Entrada utilizada por GetIndexAsync.</param>
    /// <param name="search">Entrada utilizada por GetIndexAsync.</param>
    /// <param name="tag">Entrada utilizada por GetIndexAsync.</param>
    /// <param name="page">Entrada utilizada por GetIndexAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetIndexAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<JournalIndexViewModel> GetIndexAsync(
        Guid userId,
        string? search,
        string? tag,
        int page,
        CancellationToken cancellationToken = default)
    {
        var currentPage = Math.Clamp(page, 1, MaxPage);
        var normalizedSearch = search?.Trim();
        var normalizedTag = tag?.Trim().ToLowerInvariant();

        IQueryable<JournalEntry> query = _db.JournalEntries
            .AsNoTracking()
            .Where(e =>
                (e.SharedJourneyId == null && e.UserId == userId) ||
                (e.SharedJourneyId != null &&
                    e.SharedJourney!.Members.Any(m => m.UserId == userId)));

        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            var escaped = EscapeLikePattern(normalizedSearch);
            var pattern = $"%{escaped}%";
            query = query.Where(e =>
                EF.Functions.ILike(e.Title, pattern, "\\") ||
                EF.Functions.ILike(e.Content, pattern, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(normalizedTag))
        {
            query = query.Where(e =>
                e.JournalEntryTags.Any(jt => jt.Tag.NormalizedName == normalizedTag));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        currentPage = Math.Min(currentPage, totalPages);

        var rows = await query
            .OrderByDescending(e => e.EntryDate)
            .ThenByDescending(e => e.Id)
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
            .Select(e => new
            {
                e.Id,
                e.Title,
                e.Content,
                e.EntryDate,
                AuthorDisplayName = e.User.DisplayName,
                SharedJourneyName = e.SharedJourney != null ? e.SharedJourney.Name : null,
                Tags = e.JournalEntryTags
                    .OrderBy(jt => jt.Tag.NormalizedName)
                    .Select(jt => jt.Tag.Name)
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        var timeZoneId = await GetUserTimeZoneIdAsync(userId, cancellationToken);
        return new JournalIndexViewModel
        {
            Search = normalizedSearch,
            Tag = tag?.Trim(),
            Page = currentPage,
            TotalPages = totalPages,
            TotalCount = totalCount,
            Entries = rows.Select(e => new JournalEntryListItemViewModel
            {
                Id = e.Id,
                Title = e.Title,
                Summary = BuildSummary(e.Content, 220),
                EntryDateLocal = UserTimeZoneConverter.ToLocal(e.EntryDate, timeZoneId),
                AuthorDisplayName = e.AuthorDisplayName,
                SharedJourneyName = e.SharedJourneyName,
                Tags = e.Tags
            }).ToList()
        };
    }

    /// <summary>
    /// Ejecuta la operación GetCreateModelAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="userId">Entrada utilizada por GetCreateModelAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetCreateModelAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<JournalEntryFormViewModel> GetCreateModelAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var timeZoneId = await GetUserTimeZoneIdAsync(userId, cancellationToken);
        var localNow = UserTimeZoneConverter.ToLocal(DateTimeOffset.UtcNow, timeZoneId);
        var model = new JournalEntryFormViewModel
        {
            EntryDateLocal = localNow.DateTime
        };
        await PopulateOptionsAsync(model, userId, cancellationToken);
        return model;
    }

    /// <summary>
    /// Ejecuta la operación CreateAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="userId">Entrada utilizada por CreateAsync.</param>
    /// <param name="model">Entrada utilizada por CreateAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por CreateAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<JournalOperationResult> CreateAsync(
        Guid userId,
        JournalEntryFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (!TryParseTagNames(model.TagNames, out var tagNames, out var tagError))
        {
            return JournalOperationResult.Invalid(tagError!);
        }

        var title = model.Title?.Trim() ?? string.Empty;
        var content = model.Content?.Trim() ?? string.Empty;
        if (title.Length is < 1 or > 200 || content.Length == 0)
        {
            return JournalOperationResult.Invalid("El título y el contenido del recuerdo son obligatorios.");
        }

        var userTimeZone = await GetUserTimeZoneIdAsync(userId, cancellationToken);
        if (!UserTimeZoneConverter.TryToUtc(model.EntryDateLocal, userTimeZone, out var entryDate))
        {
            return JournalOperationResult.Invalid(
                "La hora seleccionada no existe o es ambigua por el cambio horario. Elige otra hora.");
        }

        int? sharedJourneyId = null;
        if (model.IsShared)
        {
            if (!model.SharedJourneyId.HasValue ||
                !await CanWriteInJourneyAsync(model.SharedJourneyId.Value, userId, cancellationToken))
            {
                return JournalOperationResult.Forbidden();
            }

            sharedJourneyId = model.SharedJourneyId.Value;
        }

        if (model.GoalId.HasValue &&
            !await CanAssociateGoalAsync(model.GoalId.Value, userId, sharedJourneyId, cancellationToken))
        {
            return JournalOperationResult.Forbidden();
        }

        if (model.MemoryBookId.HasValue &&
            !await _db.MemoryBooks.AnyAsync(b =>
                b.Id == model.MemoryBookId.Value &&
                b.OwnerId == userId &&
                b.Status == MemoryBookStatus.Active,
                cancellationToken))
        {
            return JournalOperationResult.Forbidden();
        }

        var now = DateTimeOffset.UtcNow;
        var entry = new JournalEntry
        {
            UserId = userId,
            SharedJourneyId = sharedJourneyId,
            GoalId = model.GoalId,
            MemoryBookId = model.MemoryBookId,
            Title = title,
            Content = content,
            EntryDate = entryDate,
            CreatedAt = now,
            UpdatedAt = now
        };

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        _db.JournalEntries.Add(entry);
        await AddTagsAsync(entry, entry.UserId, tagNames, now, cancellationToken);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            _logger.LogInformation("Entrada de Journal {EntryId} creada por usuario {UserId}.", entry.Id, userId);
            return JournalOperationResult.Success(entry.Id);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await transaction.RollbackAsync(cancellationToken);
            return JournalOperationResult.Conflict(
                "Una etiqueta con el mismo nombre fue creada simultáneamente. Recarga e inténtalo otra vez.");
        }
    }

    /// <summary>
    /// Ejecuta la operación GetDetailsAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="entryId">Entrada utilizada por GetDetailsAsync.</param>
    /// <param name="userId">Entrada utilizada por GetDetailsAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetDetailsAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<JournalFetchResult<JournalEntryDetailsViewModel>> GetDetailsAsync(
        int entryId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var row = await _db.JournalEntries
            .AsNoTracking()
            .Where(e => e.Id == entryId &&
                ((e.SharedJourneyId == null && e.UserId == userId) ||
                    (e.SharedJourneyId != null &&
                        e.SharedJourney!.Members.Any(m => m.UserId == userId))))
            .Select(e => new
            {
                e.Id,
                e.Title,
                e.Content,
                e.EntryDate,
                e.CreatedAt,
                e.UpdatedAt,
                e.UserId,
                e.SharedJourneyId,
                AuthorDisplayName = e.User.DisplayName,
                SharedJourneyName = e.SharedJourney != null ? e.SharedJourney.Name : null,
                e.GoalId,
                GoalTitle = e.Goal != null ? e.Goal.Title : null,
                CanEdit = e.SharedJourneyId == null
                    ? e.UserId == userId
                    : !e.SharedJourney!.IsArchived &&
                        e.SharedJourney.Members.Any(m =>
                            m.UserId == userId &&
                            (m.Role == SharedJourneyRole.Owner || m.Role == SharedJourneyRole.Editor)),
                CanDelete = e.UserId == userId &&
                    (e.SharedJourneyId == null ||
                        (!e.SharedJourney!.IsArchived &&
                            e.SharedJourney.Members.Any(m =>
                                m.UserId == userId &&
                                (m.Role == SharedJourneyRole.Owner || m.Role == SharedJourneyRole.Editor)))),
                Tags = e.JournalEntryTags
                    .OrderBy(jt => jt.Tag.NormalizedName)
                    .Select(jt => jt.Tag.Name)
                    .ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            var exists = await _db.JournalEntries
                .AsNoTracking()
                .AnyAsync(e => e.Id == entryId, cancellationToken);
            return new JournalFetchResult<JournalEntryDetailsViewModel>(
                exists ? JournalOperationStatus.Forbidden : JournalOperationStatus.NotFound);
        }

        var timeZoneId = await GetUserTimeZoneIdAsync(userId, cancellationToken);
        return new JournalFetchResult<JournalEntryDetailsViewModel>(
            JournalOperationStatus.Succeeded,
            new JournalEntryDetailsViewModel
            {
                Id = row.Id,
                Title = row.Title,
                Content = row.Content,
                EntryDateLocal = UserTimeZoneConverter.ToLocal(row.EntryDate, timeZoneId),
                CreatedAt = row.CreatedAt,
                UpdatedAt = row.UpdatedAt,
                AuthorDisplayName = row.AuthorDisplayName,
                IsShared = row.SharedJourneyId.HasValue,
                SharedJourneyName = row.SharedJourneyName,
                GoalId = row.GoalId,
                GoalTitle = row.GoalTitle,
                CanEdit = row.CanEdit,
                CanDelete = row.CanDelete,
                Tags = row.Tags
            });
    }

    /// <summary>
    /// Ejecuta la operación GetEditModelAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="entryId">Entrada utilizada por GetEditModelAsync.</param>
    /// <param name="userId">Entrada utilizada por GetEditModelAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetEditModelAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<JournalFetchResult<JournalEntryFormViewModel>> GetEditModelAsync(
        int entryId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var row = await _db.JournalEntries
            .AsNoTracking()
            .Where(e => e.Id == entryId &&
                (e.SharedJourneyId == null
                    ? e.UserId == userId
                    : !e.SharedJourney!.IsArchived &&
                        e.SharedJourney.Members.Any(m =>
                            m.UserId == userId &&
                            (m.Role == SharedJourneyRole.Owner || m.Role == SharedJourneyRole.Editor))))
            .Select(e => new
            {
                e.Id,
                e.Title,
                e.Content,
                e.EntryDate,
                e.UpdatedAt,
                e.SharedJourneyId,
                e.GoalId,
                e.MemoryBookId,
                Tags = e.JournalEntryTags
                    .OrderBy(jt => jt.Tag.NormalizedName)
                    .Select(jt => jt.Tag.Name)
                    .ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return await FindEntryStatusAsync<JournalEntryFormViewModel>(entryId, cancellationToken);
        }

        var timeZoneId = await GetUserTimeZoneIdAsync(userId, cancellationToken);
        var model = new JournalEntryFormViewModel
        {
            Id = row.Id,
            Title = row.Title,
            Content = row.Content,
            EntryDateLocal = UserTimeZoneConverter.ToLocal(row.EntryDate, timeZoneId).DateTime,
            IsShared = row.SharedJourneyId.HasValue,
            SharedJourneyId = row.SharedJourneyId,
            GoalId = row.GoalId,
            MemoryBookId = row.MemoryBookId,
            TagNames = string.Join(", ", row.Tags),
            ExpectedUpdatedAtTicks = row.UpdatedAt.UtcTicks
        };
        await PopulateOptionsAsync(model, userId, cancellationToken);
        return new JournalFetchResult<JournalEntryFormViewModel>(
            JournalOperationStatus.Succeeded,
            model);
    }

    /// <summary>
    /// Ejecuta la operación UpdateAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="entryId">Entrada utilizada por UpdateAsync.</param>
    /// <param name="userId">Entrada utilizada por UpdateAsync.</param>
    /// <param name="model">Entrada utilizada por UpdateAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por UpdateAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<JournalOperationResult> UpdateAsync(
        int entryId,
        Guid userId,
        JournalEntryFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (model.Id != entryId)
        {
            return JournalOperationResult.Invalid("El identificador del recuerdo no coincide.");
        }

        if (!TryParseTagNames(model.TagNames, out var tagNames, out var tagError))
        {
            return JournalOperationResult.Invalid(tagError!);
        }

        var entry = await _db.JournalEntries
            .Include(e => e.JournalEntryTags)
            .SingleOrDefaultAsync(e => e.Id == entryId, cancellationToken);
        if (entry is null)
        {
            return JournalOperationResult.NotFound();
        }

        if (!await CanWriteEntryAsync(entry, userId, cancellationToken))
        {
            return JournalOperationResult.Forbidden();
        }

        if (model.ExpectedUpdatedAtTicks <= 0 ||
            entry.UpdatedAt.UtcTicks != model.ExpectedUpdatedAtTicks)
        {
            return JournalOperationResult.Conflict(
                "El recuerdo fue modificado por otra operación. Recarga antes de guardar.");
        }

        var title = model.Title?.Trim() ?? string.Empty;
        var content = model.Content?.Trim() ?? string.Empty;
        if (title.Length is < 1 or > 200 || content.Length == 0)
        {
            return JournalOperationResult.Invalid("El título y el contenido del recuerdo son obligatorios.");
        }

        var timeZoneId = await GetUserTimeZoneIdAsync(userId, cancellationToken);
        if (!UserTimeZoneConverter.TryToUtc(model.EntryDateLocal, timeZoneId, out var entryDate))
        {
            return JournalOperationResult.Invalid(
                "La hora seleccionada no existe o es ambigua por el cambio horario. Elige otra hora.");
        }

        if (model.GoalId.HasValue &&
            !await CanAssociateGoalAsync(model.GoalId.Value, userId, entry.SharedJourneyId, cancellationToken))
        {
            return JournalOperationResult.Forbidden();
        }

        var now = DateTimeOffset.UtcNow;
        _db.Entry(entry).Property(e => e.UpdatedAt).OriginalValue =
            new DateTimeOffset(model.ExpectedUpdatedAtTicks, TimeSpan.Zero);
        entry.Title = title;
        entry.Content = content;
        entry.EntryDate = entryDate;
        entry.GoalId = model.GoalId;
        if (model.MemoryBookId.HasValue &&
            !await _db.MemoryBooks.AnyAsync(b =>
                b.Id == model.MemoryBookId.Value &&
                b.OwnerId == userId &&
                b.Status == MemoryBookStatus.Active,
                cancellationToken))
        {
            return JournalOperationResult.Forbidden();
        }
        entry.MemoryBookId = model.MemoryBookId;
        entry.UpdatedAt = now;
        _db.JournalEntryTags.RemoveRange(entry.JournalEntryTags);
        entry.JournalEntryTags.Clear();
        await AddTagsAsync(entry, entry.UserId, tagNames, now, cancellationToken);

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return JournalOperationResult.Success(entryId);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return JournalOperationResult.Conflict(
                "El recuerdo fue actualizado simultáneamente. Recarga antes de guardar.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await transaction.RollbackAsync(cancellationToken);
            return JournalOperationResult.Conflict(
                "Una etiqueta con el mismo nombre fue creada simultáneamente. Recarga e inténtalo otra vez.");
        }
    }

    /// <summary>
    /// Ejecuta la operación DeleteAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Persiste los cambios mediante Entity Framework Core al invocar SaveChangesAsync. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="entryId">Entrada utilizada por DeleteAsync.</param>
    /// <param name="userId">Entrada utilizada por DeleteAsync.</param>
    /// <param name="expectedUpdatedAtTicks">Entrada utilizada por DeleteAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por DeleteAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<JournalOperationResult> DeleteAsync(
        int entryId,
        Guid userId,
        long expectedUpdatedAtTicks,
        CancellationToken cancellationToken = default)
    {
        var entry = await _db.JournalEntries
            .SingleOrDefaultAsync(e => e.Id == entryId, cancellationToken);
        if (entry is null)
        {
            return JournalOperationResult.NotFound();
        }

        if (entry.UserId != userId ||
            (entry.SharedJourneyId.HasValue &&
                !await CanWriteInJourneyAsync(entry.SharedJourneyId.Value, userId, cancellationToken)))
        {
            return JournalOperationResult.Forbidden();
        }

        if (expectedUpdatedAtTicks <= 0 ||
            entry.UpdatedAt.UtcTicks != expectedUpdatedAtTicks)
        {
            return JournalOperationResult.Conflict(
                "El recuerdo fue modificado por otra operación. Recarga antes de eliminarlo.");
        }

        _db.Entry(entry).Property(e => e.UpdatedAt).OriginalValue =
            new DateTimeOffset(expectedUpdatedAtTicks, TimeSpan.Zero);
        _db.JournalEntries.Remove(entry);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return JournalOperationResult.Success(entryId);
        }
        catch (DbUpdateConcurrencyException)
        {
            return JournalOperationResult.Conflict(
                "El recuerdo fue actualizado simultáneamente. Recarga antes de eliminarlo.");
        }
    }

    private async Task PopulateOptionsAsync(
        JournalEntryFormViewModel model,
        Guid userId,
        CancellationToken cancellationToken)
    {
        model.AvailableJourneys = await _db.SharedJourneyMembers
            .AsNoTracking()
            .Where(m =>
                m.UserId == userId &&
                (m.Role == SharedJourneyRole.Owner || m.Role == SharedJourneyRole.Editor) &&
                !m.SharedJourney.IsArchived)
            .OrderBy(m => m.SharedJourney.Name)
            .Select(m => new SelectListItem
            {
                Value = m.SharedJourneyId.ToString(),
                Text = m.SharedJourney.Name
            })
            .ToListAsync(cancellationToken);

        model.AvailableGoals = await _db.Goals
            .AsNoTracking()
            .Where(g =>
                (g.SharedJourneyId == null && g.OwnerId == userId) ||
                (g.SharedJourneyId != null &&
                    g.SharedJourney!.Members.Any(m =>
                        m.UserId == userId &&
                        (m.Role == SharedJourneyRole.Owner || m.Role == SharedJourneyRole.Editor))))
            .OrderBy(g => g.Title)
            .Select(g => new SelectListItem
            {
                Value = g.Id.ToString(),
                Text = g.SharedJourneyId == null
                    ? $"{g.Title} (personal)"
                    : $"{g.Title} ({g.SharedJourney!.Name})"
            })
            .ToListAsync(cancellationToken);

        model.AvailableMemoryBooks = await _db.MemoryBooks
            .AsNoTracking()
            .Where(b =>
                b.OwnerId == userId &&
                b.Status == MemoryBookStatus.Active)
            .OrderBy(b => b.Title)
            .Select(b => new SelectListItem
            {
                Value = b.Id.ToString(),
                Text = b.Title
            })
            .ToListAsync(cancellationToken);
    }

    private async Task AddTagsAsync(
        JournalEntry entry,
        Guid tagOwnerId,
        IReadOnlyList<string> tagNames,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (tagNames.Count == 0)
        {
            return;
        }

        var normalizedNames = tagNames.Select(n => n.ToLowerInvariant()).ToArray();
        var existingTags = await _db.Tags
            .Where(t => t.UserId == tagOwnerId && normalizedNames.Contains(t.NormalizedName))
            .ToListAsync(cancellationToken);
        var tagsByName = existingTags.ToDictionary(t => t.NormalizedName, StringComparer.Ordinal);

        foreach (var tagName in tagNames)
        {
            var normalizedName = tagName.ToLowerInvariant();
            if (!tagsByName.TryGetValue(normalizedName, out var tag))
            {
                tag = new Tag
                {
                    UserId = tagOwnerId,
                    Name = tagName,
                    CreatedAt = now
                };
                _db.Tags.Add(tag);
                tagsByName.Add(normalizedName, tag);
            }

            entry.JournalEntryTags.Add(new JournalEntryTag
            {
                JournalEntry = entry,
                Tag = tag
            });
        }
    }

    private async Task<bool> CanWriteEntryAsync(
        JournalEntry entry,
        Guid userId,
        CancellationToken cancellationToken)
    {
        if (entry.SharedJourneyId is null)
        {
            return entry.UserId == userId;
        }

        return await CanWriteInJourneyAsync(entry.SharedJourneyId.Value, userId, cancellationToken);
    }

    private Task<bool> CanWriteInJourneyAsync(
        int journeyId,
        Guid userId,
        CancellationToken cancellationToken) =>
        _db.SharedJourneyMembers
            .AnyAsync(m =>
                m.SharedJourneyId == journeyId &&
                m.UserId == userId &&
                (m.Role == SharedJourneyRole.Owner || m.Role == SharedJourneyRole.Editor) &&
                !m.SharedJourney.IsArchived,
                cancellationToken);

    private Task<bool> CanAssociateGoalAsync(
        int goalId,
        Guid userId,
        int? sharedJourneyId,
        CancellationToken cancellationToken) =>
        _db.Goals.AnyAsync(g =>
            g.Id == goalId &&
            (sharedJourneyId == null
                ? g.SharedJourneyId == null && g.OwnerId == userId
                : g.SharedJourneyId == sharedJourneyId &&
                    g.SharedJourney!.Members.Any(m =>
                        m.UserId == userId &&
                        (m.Role == SharedJourneyRole.Owner || m.Role == SharedJourneyRole.Editor))),
            cancellationToken);

    private async Task<string> GetUserTimeZoneIdAsync(
        Guid userId,
        CancellationToken cancellationToken) =>
        await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.TimeZoneId)
            .SingleAsync(cancellationToken);

    private async Task<JournalFetchResult<T>> FindEntryStatusAsync<T>(
        int entryId,
        CancellationToken cancellationToken)
    {
        var exists = await _db.JournalEntries
            .AsNoTracking()
            .AnyAsync(e => e.Id == entryId, cancellationToken);
        return new JournalFetchResult<T>(
            exists ? JournalOperationStatus.Forbidden : JournalOperationStatus.NotFound);
    }

    private static bool TryParseTagNames(
        string? raw,
        out IReadOnlyList<string> tagNames,
        out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(raw))
        {
            tagNames = [];
            return true;
        }

        var names = raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(n => n.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (names.Any(n => n.Length > 60))
        {
            tagNames = [];
            error = "Cada etiqueta debe tener como máximo 60 caracteres.";
            return false;
        }

        tagNames = names;
        return true;
    }

    private static string EscapeLikePattern(string input) =>
        input.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);

    private static string BuildSummary(string content, int maximumLength)
    {
        var normalized = string.Join(' ', content.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return normalized.Length <= maximumLength
            ? normalized
            : $"{normalized[..maximumLength].TrimEnd()}…";
    }
}
