using Microsoft.AspNetCore.Mvc.Rendering;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.Goals;

namespace TimeCapsule.Services.Goals;

/// <summary>
/// Tipo de contrato usado para representar datos o estados compartidos por el servicio y sus consumidores.
/// </summary>
public enum GoalOperationStatus
{
    Succeeded = 0,
    NotFound = 1,
    Forbidden = 2,
    ValidationFailed = 3,
    Conflict = 4
}

/// <summary>
/// Tipo de contrato usado para representar datos o estados compartidos por el servicio y sus consumidores.
/// </summary>
public sealed record GoalOperationResult(
    GoalOperationStatus Status,
    int? GoalId = null,
    string? ErrorField = null,
    string? ErrorMessage = null)
{
    public bool Succeeded => Status == GoalOperationStatus.Succeeded;

    /// <summary>
    /// Ejecuta la operación Ok con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="null">Entrada utilizada por Ok.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static GoalOperationResult Ok(int? goalId = null) =>
        new(GoalOperationStatus.Succeeded, goalId);

    /// <summary>
    /// Ejecuta la operación NotFound con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="null">Entrada utilizada por NotFound.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static GoalOperationResult NotFound(string? message = null) =>
        new(GoalOperationStatus.NotFound, ErrorMessage: message ?? "El objetivo solicitado no existe.");

    /// <summary>
    /// Ejecuta la operación Forbidden con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="null">Entrada utilizada por Forbidden.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static GoalOperationResult Forbidden(string? message = null) =>
        new(GoalOperationStatus.Forbidden, ErrorMessage: message ?? "No tienes permisos para realizar esta operación.");

    /// <summary>
    /// Ejecuta la operación ValidationFailed con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="message">Entrada utilizada por ValidationFailed.</param>
    /// <param name="null">Entrada utilizada por ValidationFailed.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static GoalOperationResult ValidationFailed(string message, string? field = null) =>
        new(GoalOperationStatus.ValidationFailed, ErrorField: field, ErrorMessage: message);

    /// <summary>
    /// Ejecuta la operación Conflict con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="message">Entrada utilizada por Conflict.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static GoalOperationResult Conflict(string message) =>
        new(GoalOperationStatus.Conflict, ErrorMessage: message);
}

/// <summary>
/// Tipo de contrato usado para representar datos o estados compartidos por el servicio y sus consumidores.
/// </summary>
public sealed record GoalFetchResult<T>(GoalOperationStatus Status, T? Data = default, string? ErrorMessage = null)
{
    public bool Succeeded => Status == GoalOperationStatus.Succeeded;
}

/// <summary>
/// Interfaz que define el contrato público de operaciones y resultados del componente, incluyendo estados de éxito, validación, conflicto, ausencia y autorización.
/// </summary>
public interface IGoalService
{
    Task<GoalListViewModel> GetGoalsAsync(
        Guid userId,
        GoalListFilterViewModel filter,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación GetWritableSharedJourneysAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="userId">Entrada exigida por el contrato de GetWritableSharedJourneysAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de GetWritableSharedJourneysAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<IReadOnlyList<SelectListItem>> GetWritableSharedJourneysAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación CreateGoalAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="userId">Entrada exigida por el contrato de CreateGoalAsync.</param>
    /// <param name="model">Entrada exigida por el contrato de CreateGoalAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de CreateGoalAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<GoalOperationResult> CreateGoalAsync(
        Guid userId,
        CreateGoalViewModel model,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación GetGoalDetailsAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="goalId">Entrada exigida por el contrato de GetGoalDetailsAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de GetGoalDetailsAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de GetGoalDetailsAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<GoalFetchResult<GoalDetailsViewModel>> GetGoalDetailsAsync(
        int goalId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación GetGoalForEditAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="goalId">Entrada exigida por el contrato de GetGoalForEditAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de GetGoalForEditAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de GetGoalForEditAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<GoalFetchResult<EditGoalViewModel>> GetGoalForEditAsync(
        int goalId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación UpdateGoalAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="goalId">Entrada exigida por el contrato de UpdateGoalAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de UpdateGoalAsync.</param>
    /// <param name="model">Entrada exigida por el contrato de UpdateGoalAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de UpdateGoalAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<GoalOperationResult> UpdateGoalAsync(
        int goalId,
        Guid userId,
        EditGoalViewModel model,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación UpdateProgressAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="goalId">Entrada exigida por el contrato de UpdateProgressAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de UpdateProgressAsync.</param>
    /// <param name="progress">Entrada exigida por el contrato de UpdateProgressAsync.</param>
    /// <param name="expectedUpdatedAtTicks">Entrada exigida por el contrato de UpdateProgressAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de UpdateProgressAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<GoalOperationResult> UpdateProgressAsync(
        int goalId,
        Guid userId,
        int progress,
        long? expectedUpdatedAtTicks,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación ChangeStatusAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="goalId">Entrada exigida por el contrato de ChangeStatusAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de ChangeStatusAsync.</param>
    /// <param name="newStatus">Entrada exigida por el contrato de ChangeStatusAsync.</param>
    /// <param name="expectedUpdatedAtTicks">Entrada exigida por el contrato de ChangeStatusAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de ChangeStatusAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<GoalOperationResult> ChangeStatusAsync(
        int goalId,
        Guid userId,
        GoalStatus newStatus,
        long? expectedUpdatedAtTicks,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación ChangeProgressModeAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="goalId">Entrada exigida por el contrato de ChangeProgressModeAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de ChangeProgressModeAsync.</param>
    /// <param name="newMode">Entrada exigida por el contrato de ChangeProgressModeAsync.</param>
    /// <param name="expectedUpdatedAtTicks">Entrada exigida por el contrato de ChangeProgressModeAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de ChangeProgressModeAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<GoalOperationResult> ChangeProgressModeAsync(
        int goalId,
        Guid userId,
        GoalProgressMode newMode,
        long? expectedUpdatedAtTicks,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación GetGoalForDeleteAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="goalId">Entrada exigida por el contrato de GetGoalForDeleteAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de GetGoalForDeleteAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de GetGoalForDeleteAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<GoalFetchResult<DeleteGoalViewModel>> GetGoalForDeleteAsync(
        int goalId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación DeleteGoalAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="goalId">Entrada exigida por el contrato de DeleteGoalAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de DeleteGoalAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de DeleteGoalAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<GoalOperationResult> DeleteGoalAsync(
        int goalId,
        Guid userId,
        CancellationToken cancellationToken = default);
}
