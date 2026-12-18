using TimeCapsule.Models.ViewModels.Journal;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Services.Journal;

/// <summary>
/// Tipo de contrato usado para representar datos o estados compartidos por el servicio y sus consumidores.
/// </summary>
public sealed record MemoryBookOperationResult(
    bool Succeeded,
    string? ErrorMessage = null,
    int? BookId = null);

/// <summary>
/// Interfaz que define el contrato público de operaciones y resultados del componente, incluyendo estados de éxito, validación, conflicto, ausencia y autorización.
/// </summary>
public interface IMemoryBookService
{
    Task<IReadOnlyList<MemoryBookListItemViewModel>> GetIndexAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación CreateAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="userId">Entrada exigida por el contrato de CreateAsync.</param>
    /// <param name="model">Entrada exigida por el contrato de CreateAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de CreateAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<MemoryBookOperationResult> CreateAsync(
        Guid userId,
        MemoryBookFormViewModel model,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación GetForEditAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="bookId">Entrada exigida por el contrato de GetForEditAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de GetForEditAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de GetForEditAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<MemoryBookFormViewModel?> GetForEditAsync(
        int bookId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación UpdateAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="bookId">Entrada exigida por el contrato de UpdateAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de UpdateAsync.</param>
    /// <param name="model">Entrada exigida por el contrato de UpdateAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de UpdateAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<MemoryBookOperationResult> UpdateAsync(
        int bookId,
        Guid userId,
        MemoryBookFormViewModel model,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación SetCoverAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="bookId">Entrada exigida por el contrato de SetCoverAsync.</param>
    /// <param name="ownerUserId">Entrada exigida por el contrato de SetCoverAsync.</param>
    /// <param name="imageId">Entrada exigida por el contrato de SetCoverAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de SetCoverAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<MemoryBookOperationResult> SetCoverAsync(
        int bookId,
        Guid ownerUserId,
        Guid imageId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación RemoveCoverAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="bookId">Entrada exigida por el contrato de RemoveCoverAsync.</param>
    /// <param name="ownerUserId">Entrada exigida por el contrato de RemoveCoverAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de RemoveCoverAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<MemoryBookOperationResult> RemoveCoverAsync(
        int bookId,
        Guid ownerUserId,
        CancellationToken cancellationToken = default);
}
