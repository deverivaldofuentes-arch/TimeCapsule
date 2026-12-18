using TimeCapsule.Models.ViewModels.Journal;

namespace TimeCapsule.Services.Journal;

/// <summary>
/// Tipo de contrato usado para representar datos o estados compartidos por el servicio y sus consumidores.
/// </summary>
public enum JournalOperationStatus
{
    Succeeded,
    NotFound,
    Forbidden,
    ValidationFailed,
    Conflict
}

/// <summary>
/// Tipo de contrato usado para representar datos o estados compartidos por el servicio y sus consumidores.
/// </summary>
public sealed record JournalOperationResult(
    JournalOperationStatus Status,
    int? EntryId = null,
    string? ErrorMessage = null)
{
    public bool Succeeded => Status == JournalOperationStatus.Succeeded;

    /// <summary>
    /// Ejecuta la operación Success con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="null">Entrada utilizada por Success.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static JournalOperationResult Success(int? entryId = null) =>
        new(JournalOperationStatus.Succeeded, entryId);

    /// <summary>
    /// Ejecuta la operación NotFound con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static JournalOperationResult NotFound() =>
        new(JournalOperationStatus.NotFound);

    /// <summary>
    /// Ejecuta la operación Forbidden con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static JournalOperationResult Forbidden() =>
        new(JournalOperationStatus.Forbidden);

    /// <summary>
    /// Ejecuta la operación Invalid con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="message">Entrada utilizada por Invalid.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static JournalOperationResult Invalid(string message) =>
        new(JournalOperationStatus.ValidationFailed, ErrorMessage: message);

    /// <summary>
    /// Ejecuta la operación Conflict con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="message">Entrada utilizada por Conflict.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static JournalOperationResult Conflict(string message) =>
        new(JournalOperationStatus.Conflict, ErrorMessage: message);
}

/// <summary>
/// Tipo de contrato usado para representar datos o estados compartidos por el servicio y sus consumidores.
/// </summary>
public sealed record JournalFetchResult<T>(
    JournalOperationStatus Status,
    T? Data = default,
    string? ErrorMessage = null)
{
    public bool Succeeded => Status == JournalOperationStatus.Succeeded;
}

/// <summary>
/// Interfaz que define el contrato público de operaciones y resultados del componente, incluyendo estados de éxito, validación, conflicto, ausencia y autorización.
/// </summary>
public interface IJournalService
{
    Task<JournalIndexViewModel> GetIndexAsync(
        Guid userId,
        string? search,
        string? tag,
        int page,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación GetCreateModelAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="userId">Entrada exigida por el contrato de GetCreateModelAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de GetCreateModelAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<JournalEntryFormViewModel> GetCreateModelAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación CreateAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="userId">Entrada exigida por el contrato de CreateAsync.</param>
    /// <param name="model">Entrada exigida por el contrato de CreateAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de CreateAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<JournalOperationResult> CreateAsync(
        Guid userId,
        JournalEntryFormViewModel model,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación GetDetailsAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="entryId">Entrada exigida por el contrato de GetDetailsAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de GetDetailsAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de GetDetailsAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<JournalFetchResult<JournalEntryDetailsViewModel>> GetDetailsAsync(
        int entryId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación GetEditModelAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="entryId">Entrada exigida por el contrato de GetEditModelAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de GetEditModelAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de GetEditModelAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<JournalFetchResult<JournalEntryFormViewModel>> GetEditModelAsync(
        int entryId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación UpdateAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="entryId">Entrada exigida por el contrato de UpdateAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de UpdateAsync.</param>
    /// <param name="model">Entrada exigida por el contrato de UpdateAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de UpdateAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<JournalOperationResult> UpdateAsync(
        int entryId,
        Guid userId,
        JournalEntryFormViewModel model,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación DeleteAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="entryId">Entrada exigida por el contrato de DeleteAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de DeleteAsync.</param>
    /// <param name="expectedUpdatedAtTicks">Entrada exigida por el contrato de DeleteAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de DeleteAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<JournalOperationResult> DeleteAsync(
        int entryId,
        Guid userId,
        long expectedUpdatedAtTicks,
        CancellationToken cancellationToken = default);
}
