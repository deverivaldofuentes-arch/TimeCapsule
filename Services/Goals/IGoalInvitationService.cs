using TimeCapsule.Models.ViewModels.Goals;
using TimeCapsule.Models.ViewModels.Users;

namespace TimeCapsule.Services.Goals;

/// <summary>
/// Tipo de contrato usado para representar datos o estados compartidos por el servicio y sus consumidores.
/// </summary>
public sealed record GoalInvitationOperationResult(
    GoalOperationStatus Status,
    string? ErrorMessage = null,
    int? GoalId = null,
    IReadOnlyList<Guid>? InvitationIds = null)
{
    public bool Succeeded => Status == GoalOperationStatus.Succeeded;

    /// <summary>
    /// Ejecuta la operación Ok con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="null">Entrada utilizada por Ok.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static GoalInvitationOperationResult Ok(
        int? goalId = null,
        IReadOnlyList<Guid>? invitationIds = null) =>
        new(GoalOperationStatus.Succeeded, GoalId: goalId, InvitationIds: invitationIds);

    /// <summary>
    /// Ejecuta la operación NotFound con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static GoalInvitationOperationResult NotFound() =>
        new(GoalOperationStatus.NotFound, "El objetivo o la invitación solicitada no existe.");

    /// <summary>
    /// Ejecuta la operación Forbidden con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static GoalInvitationOperationResult Forbidden() =>
        new(GoalOperationStatus.Forbidden, "No tienes permisos para realizar esta operación.");

    /// <summary>
    /// Ejecuta la operación ValidationFailed con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="message">Entrada utilizada por ValidationFailed.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static GoalInvitationOperationResult ValidationFailed(string message) =>
        new(GoalOperationStatus.ValidationFailed, message);

    /// <summary>
    /// Ejecuta la operación Conflict con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="message">Entrada utilizada por Conflict.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static GoalInvitationOperationResult Conflict(string message) =>
        new(GoalOperationStatus.Conflict, message);
}

/// <summary>
/// Interfaz que define el contrato público de operaciones y resultados del componente, incluyendo estados de éxito, validación, conflicto, ausencia y autorización.
/// </summary>
public interface IGoalInvitationService
{
    Task<IReadOnlyList<RegisteredUserSearchItemViewModel>> SearchUsersAsync(
        Guid currentUserId,
        string? query,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación GetAvailableUsersAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="goalId">Entrada exigida por el contrato de GetAvailableUsersAsync.</param>
    /// <param name="currentUserId">Entrada exigida por el contrato de GetAvailableUsersAsync.</param>
    /// <param name="query">Entrada exigida por el contrato de GetAvailableUsersAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de GetAvailableUsersAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<GoalFetchResult<IReadOnlyList<RegisteredUserSearchItemViewModel>>> GetAvailableUsersAsync(
        int goalId,
        Guid currentUserId,
        string? query,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación InviteUsersAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="goalId">Entrada exigida por el contrato de InviteUsersAsync.</param>
    /// <param name="currentUserId">Entrada exigida por el contrato de InviteUsersAsync.</param>
    /// <param name="model">Entrada exigida por el contrato de InviteUsersAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de InviteUsersAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<GoalInvitationOperationResult> InviteUsersAsync(
        int goalId,
        Guid currentUserId,
        CreateGoalInvitationsViewModel model,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación GetGoalInvitationsAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="goalId">Entrada exigida por el contrato de GetGoalInvitationsAsync.</param>
    /// <param name="currentUserId">Entrada exigida por el contrato de GetGoalInvitationsAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de GetGoalInvitationsAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<GoalFetchResult<IReadOnlyList<GoalInvitationViewModel>>> GetGoalInvitationsAsync(
        int goalId,
        Guid currentUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación GetGoalParticipantsAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="goalId">Entrada exigida por el contrato de GetGoalParticipantsAsync.</param>
    /// <param name="currentUserId">Entrada exigida por el contrato de GetGoalParticipantsAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de GetGoalParticipantsAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<GoalFetchResult<IReadOnlyList<GoalParticipantViewModel>>> GetGoalParticipantsAsync(
        int goalId,
        Guid currentUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación GetMyInvitationsAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="currentUserId">Entrada exigida por el contrato de GetMyInvitationsAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de GetMyInvitationsAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<IReadOnlyList<GoalInvitationViewModel>> GetMyInvitationsAsync(
        Guid currentUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación AcceptAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="invitationId">Entrada exigida por el contrato de AcceptAsync.</param>
    /// <param name="currentUserId">Entrada exigida por el contrato de AcceptAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de AcceptAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<GoalInvitationOperationResult> AcceptAsync(
        Guid invitationId,
        Guid currentUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación RejectAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="invitationId">Entrada exigida por el contrato de RejectAsync.</param>
    /// <param name="currentUserId">Entrada exigida por el contrato de RejectAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de RejectAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<GoalInvitationOperationResult> RejectAsync(
        Guid invitationId,
        Guid currentUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación RevokeAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="invitationId">Entrada exigida por el contrato de RevokeAsync.</param>
    /// <param name="currentUserId">Entrada exigida por el contrato de RevokeAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de RevokeAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<GoalInvitationOperationResult> RevokeAsync(
        Guid invitationId,
        Guid currentUserId,
        CancellationToken cancellationToken = default);
}
