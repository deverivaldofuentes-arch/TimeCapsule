using TimeCapsule.Models.ViewModels.TimeCapsules;

namespace TimeCapsule.Services.TimeCapsules;

/// <summary>
/// Tipo de contrato usado para representar datos o estados compartidos por el servicio y sus consumidores.
/// </summary>
public enum TimeCapsuleOperationStatus
{
    Succeeded,
    NotFound,
    Forbidden,
    ValidationFailed
}

/// <summary>
/// Tipo de contrato usado para representar datos o estados compartidos por el servicio y sus consumidores.
/// </summary>
public sealed record TimeCapsuleOperationResult(
    TimeCapsuleOperationStatus Status,
    int? CapsuleId = null,
    string? ErrorMessage = null)
{
    public bool Succeeded => Status == TimeCapsuleOperationStatus.Succeeded;
}

/// <summary>
/// Tipo de contrato usado para representar datos o estados compartidos por el servicio y sus consumidores.
/// </summary>
public sealed record TimeCapsuleFetchResult<T>(
    TimeCapsuleOperationStatus Status,
    T? Data = default)
{
    public bool Succeeded => Status == TimeCapsuleOperationStatus.Succeeded;
}

/// <summary>
/// Interfaz que define el contrato público de operaciones y resultados del componente, incluyendo estados de éxito, validación, conflicto, ausencia y autorización.
/// </summary>
public interface ITimeCapsuleService
{
    Task<TimeCapsuleIndexViewModel> GetIndexAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación GetCreateModelAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="userId">Entrada exigida por el contrato de GetCreateModelAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de GetCreateModelAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<TimeCapsuleFormViewModel> GetCreateModelAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación CreateAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="userId">Entrada exigida por el contrato de CreateAsync.</param>
    /// <param name="model">Entrada exigida por el contrato de CreateAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de CreateAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<TimeCapsuleOperationResult> CreateAsync(
        Guid userId,
        TimeCapsuleFormViewModel model,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación GetDetailsAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="capsuleId">Entrada exigida por el contrato de GetDetailsAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de GetDetailsAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de GetDetailsAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<TimeCapsuleFetchResult<TimeCapsuleDetailsViewModel>> GetDetailsAsync(
        int capsuleId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación OpenAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="capsuleId">Entrada exigida por el contrato de OpenAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de OpenAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de OpenAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<TimeCapsuleOperationResult> OpenAsync(
        int capsuleId,
        Guid userId,
        CancellationToken cancellationToken = default);
}
