using Microsoft.EntityFrameworkCore;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.Journal;

namespace TimeCapsule.Services.Journal;

/// <summary>
/// Servicio de aplicación que implementa la lógica del dominio representado por MemoryBookService. Coordina consultas y persistencia mediante las dependencias inyectadas y prepara resultados para los controladores.
/// </summary>
public sealed class MemoryBookService : IMemoryBookService
{
    private readonly ApplicationDbContext _db;

    /// <summary>
    /// Ejecuta la operación MemoryBookService con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="db">Entrada utilizada por MemoryBookService.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public MemoryBookService(ApplicationDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Ejecuta la operación GetIndexAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Persiste los cambios mediante Entity Framework Core al invocar SaveChangesAsync.
    /// </summary>
    /// <param name="userId">Entrada utilizada por GetIndexAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetIndexAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IReadOnlyList<MemoryBookListItemViewModel>> GetIndexAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _db.MemoryBooks
            .AsNoTracking()
            .Where(b => b.OwnerId == userId)
            .OrderByDescending(b => b.UpdatedAt)
            .Select(b => new MemoryBookListItemViewModel
            {
                Id = b.Id,
                Title = b.Title,
                Description = b.Description,
                CoverImageId = b.CoverImageId,
                Status = b.Status,
                EntryCount = b.Entries.Count,
                UpdatedAt = b.UpdatedAt
            })
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación CreateAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Persiste los cambios mediante Entity Framework Core al invocar SaveChangesAsync.
    /// </summary>
    /// <param name="userId">Entrada utilizada por CreateAsync.</param>
    /// <param name="model">Entrada utilizada por CreateAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por CreateAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<MemoryBookOperationResult> CreateAsync(
        Guid userId,
        MemoryBookFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        var title = model.Title?.Trim() ?? string.Empty;
        if (title.Length is < 2 or > 150)
        {
            return new MemoryBookOperationResult(false, "El título debe tener entre 2 y 150 caracteres.");
        }

        var now = DateTimeOffset.UtcNow;
        var book = new MemoryBook
        {
            OwnerId = userId,
            Title = title,
            Description = string.IsNullOrWhiteSpace(model.Description)
                ? null
                : model.Description.Trim(),
            Status = model.Status,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _db.MemoryBooks.AddAsync(book, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        return new MemoryBookOperationResult(true, BookId: book.Id);
    }

    /// <summary>
    /// Ejecuta la operación GetForEditAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Persiste los cambios mediante Entity Framework Core al invocar SaveChangesAsync.
    /// </summary>
    /// <param name="bookId">Entrada utilizada por GetForEditAsync.</param>
    /// <param name="userId">Entrada utilizada por GetForEditAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetForEditAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<MemoryBookFormViewModel?> GetForEditAsync(
        int bookId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _db.MemoryBooks
            .AsNoTracking()
            .Where(b => b.Id == bookId && b.OwnerId == userId)
            .Select(b => new MemoryBookFormViewModel
            {
                Id = b.Id,
                Title = b.Title,
                Description = b.Description,
                Status = b.Status,
                CoverImageId = b.CoverImageId
            })
            .SingleOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación UpdateAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Persiste los cambios mediante Entity Framework Core al invocar SaveChangesAsync.
    /// </summary>
    /// <param name="bookId">Entrada utilizada por UpdateAsync.</param>
    /// <param name="userId">Entrada utilizada por UpdateAsync.</param>
    /// <param name="model">Entrada utilizada por UpdateAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por UpdateAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<MemoryBookOperationResult> UpdateAsync(
        int bookId,
        Guid userId,
        MemoryBookFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        var book = await _db.MemoryBooks
            .SingleOrDefaultAsync(b => b.Id == bookId && b.OwnerId == userId, cancellationToken);
        if (book is null)
        {
            return new MemoryBookOperationResult(false, "Libro no encontrado.");
        }

        var title = model.Title?.Trim() ?? string.Empty;
        if (title.Length is < 2 or > 150)
        {
            return new MemoryBookOperationResult(false, "El título debe tener entre 2 y 150 caracteres.");
        }

        book.Title = title;
        book.Description = string.IsNullOrWhiteSpace(model.Description)
            ? null
            : model.Description.Trim();
        book.Status = model.Status;
        book.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        return new MemoryBookOperationResult(true, BookId: book.Id);
    }

    /// <summary>
    /// Ejecuta la operación SetCoverAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Persiste los cambios mediante Entity Framework Core al invocar SaveChangesAsync.
    /// </summary>
    /// <param name="bookId">Entrada utilizada por SetCoverAsync.</param>
    /// <param name="ownerUserId">Entrada utilizada por SetCoverAsync.</param>
    /// <param name="imageId">Entrada utilizada por SetCoverAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por SetCoverAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<MemoryBookOperationResult> SetCoverAsync(
        int bookId,
        Guid ownerUserId,
        Guid imageId,
        CancellationToken cancellationToken = default)
    {
        var book = await _db.MemoryBooks
            .SingleOrDefaultAsync(b => b.Id == bookId && b.OwnerId == ownerUserId, cancellationToken);
        if (book is null)
        {
            return new MemoryBookOperationResult(false, "Libro no encontrado.");
        }

        var image = await _db.ImageAssets
            .FirstOrDefaultAsync(i =>
                i.Id == imageId &&
                i.OwnerUserId == ownerUserId &&
                i.Kind == ImageAssetKind.MemoryBookCover,
                cancellationToken);
        if (image is null)
        {
            return new MemoryBookOperationResult(false, "La imagen no pertenece al usuario.");
        }

        var previousId = book.CoverImageId;
        book.CoverImageId = image.Id;
        book.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        if (previousId.HasValue && previousId.Value != image.Id)
        {
            var previous = await _db.ImageAssets
                .FirstOrDefaultAsync(i =>
                    i.Id == previousId.Value &&
                    i.OwnerUserId == ownerUserId,
                    cancellationToken);
            if (previous is not null)
            {
                _db.ImageAssets.Remove(previous);
                await _db.SaveChangesAsync(cancellationToken);
            }
        }

        return new MemoryBookOperationResult(true, BookId: book.Id);
    }

    /// <summary>
    /// Ejecuta la operación RemoveCoverAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Persiste los cambios mediante Entity Framework Core al invocar SaveChangesAsync.
    /// </summary>
    /// <param name="bookId">Entrada utilizada por RemoveCoverAsync.</param>
    /// <param name="ownerUserId">Entrada utilizada por RemoveCoverAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por RemoveCoverAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<MemoryBookOperationResult> RemoveCoverAsync(
        int bookId,
        Guid ownerUserId,
        CancellationToken cancellationToken = default)
    {
        var book = await _db.MemoryBooks
            .SingleOrDefaultAsync(b => b.Id == bookId && b.OwnerId == ownerUserId, cancellationToken);
        if (book is null)
        {
            return new MemoryBookOperationResult(false, "Libro no encontrado.");
        }

        var previousId = book.CoverImageId;
        book.CoverImageId = null;
        book.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        if (previousId.HasValue)
        {
            var previous = await _db.ImageAssets
                .FirstOrDefaultAsync(i =>
                    i.Id == previousId.Value &&
                    i.OwnerUserId == ownerUserId,
                    cancellationToken);
            if (previous is not null)
            {
                _db.ImageAssets.Remove(previous);
                await _db.SaveChangesAsync(cancellationToken);
            }
        }

        return new MemoryBookOperationResult(true, BookId: book.Id);
    }
}
