using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.Milestones;
using TimeCapsule.Services.Goals;

namespace TimeCapsule.Services.Milestones;

/// <summary>
/// Tipo de contrato usado para representar datos o estados compartidos por el servicio y sus consumidores.
/// </summary>
public sealed record MilestoneOperationResult(
    GoalOperationStatus Status,
    int? MilestoneId = null,
    int? GoalId = null,
    string? ErrorField = null,
    string? ErrorMessage = null)
{
    public bool Succeeded => Status == GoalOperationStatus.Succeeded;

    /// <summary>
    /// Ejecuta la operación Ok con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="milestoneId">Entrada utilizada por Ok.</param>
    /// <param name="goalId">Entrada utilizada por Ok.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static MilestoneOperationResult Ok(int milestoneId, int goalId) =>
        new(GoalOperationStatus.Succeeded, milestoneId, goalId);

    /// <summary>
    /// Ejecuta la operación NotFound con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="null">Entrada utilizada por NotFound.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static MilestoneOperationResult NotFound(string? message = null) =>
        new(GoalOperationStatus.NotFound, ErrorMessage: message ?? "El hito o el objetivo solicitado no existe.");

    /// <summary>
    /// Ejecuta la operación Forbidden con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="null">Entrada utilizada por Forbidden.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static MilestoneOperationResult Forbidden(string? message = null) =>
        new(GoalOperationStatus.Forbidden, ErrorMessage: message ?? "No tienes permisos para realizar esta operación.");

    /// <summary>
    /// Ejecuta la operación ValidationFailed con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="message">Entrada utilizada por ValidationFailed.</param>
    /// <param name="null">Entrada utilizada por ValidationFailed.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static MilestoneOperationResult ValidationFailed(string message, string? field = null, int? goalId = null) =>
        new(GoalOperationStatus.ValidationFailed, GoalId: goalId, ErrorField: field, ErrorMessage: message);

    /// <summary>
    /// Ejecuta la operación Conflict con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="message">Entrada utilizada por Conflict.</param>
    /// <param name="null">Entrada utilizada por Conflict.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static MilestoneOperationResult Conflict(string message, int? milestoneId = null, int? goalId = null) =>
        new(GoalOperationStatus.Conflict, milestoneId, goalId, ErrorMessage: message);
}

/// <summary>
/// Interfaz que define el contrato público de operaciones y resultados del componente, incluyendo estados de éxito, validación, conflicto, ausencia y autorización.
/// </summary>
public interface IMilestoneService
{
    Task<GoalFetchResult<CreateMilestoneViewModel>> GetCreateContextAsync(
        int goalId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación CreateMilestoneAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="userId">Entrada exigida por el contrato de CreateMilestoneAsync.</param>
    /// <param name="model">Entrada exigida por el contrato de CreateMilestoneAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de CreateMilestoneAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<MilestoneOperationResult> CreateMilestoneAsync(
        Guid userId,
        CreateMilestoneViewModel model,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación GetMilestoneDetailsAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="milestoneId">Entrada exigida por el contrato de GetMilestoneDetailsAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de GetMilestoneDetailsAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de GetMilestoneDetailsAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<GoalFetchResult<MilestoneDetailsViewModel>> GetMilestoneDetailsAsync(
        int milestoneId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación GetMilestoneForEditAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="milestoneId">Entrada exigida por el contrato de GetMilestoneForEditAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de GetMilestoneForEditAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de GetMilestoneForEditAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<GoalFetchResult<EditMilestoneViewModel>> GetMilestoneForEditAsync(
        int milestoneId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación UpdateMilestoneAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="milestoneId">Entrada exigida por el contrato de UpdateMilestoneAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de UpdateMilestoneAsync.</param>
    /// <param name="model">Entrada exigida por el contrato de UpdateMilestoneAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de UpdateMilestoneAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<MilestoneOperationResult> UpdateMilestoneAsync(
        int milestoneId,
        Guid userId,
        EditMilestoneViewModel model,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación ChangeStatusAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="milestoneId">Entrada exigida por el contrato de ChangeStatusAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de ChangeStatusAsync.</param>
    /// <param name="newStatus">Entrada exigida por el contrato de ChangeStatusAsync.</param>
    /// <param name="expectedUpdatedAtTicks">Entrada exigida por el contrato de ChangeStatusAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de ChangeStatusAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<MilestoneOperationResult> ChangeStatusAsync(
        int milestoneId,
        Guid userId,
        MilestoneStatus newStatus,
        long? expectedUpdatedAtTicks,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación GetMilestoneForDeleteAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="milestoneId">Entrada exigida por el contrato de GetMilestoneForDeleteAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de GetMilestoneForDeleteAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de GetMilestoneForDeleteAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<GoalFetchResult<DeleteMilestoneViewModel>> GetMilestoneForDeleteAsync(
        int milestoneId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación DeleteMilestoneAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="milestoneId">Entrada exigida por el contrato de DeleteMilestoneAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de DeleteMilestoneAsync.</param>
    /// <param name="expectedUpdatedAtTicks">Entrada exigida por el contrato de DeleteMilestoneAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de DeleteMilestoneAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<MilestoneOperationResult> DeleteMilestoneAsync(
        int milestoneId,
        Guid userId,
        long? expectedUpdatedAtTicks,
        CancellationToken cancellationToken = default);
}
