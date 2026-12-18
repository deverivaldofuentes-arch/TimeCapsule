using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.SharedJourneys;

namespace TimeCapsule.Services.SharedJourneys;

/// <summary>
/// Tipo de contrato usado para representar datos o estados compartidos por el servicio y sus consumidores.
/// </summary>
public enum SharedJourneyOperationStatus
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
public sealed record SharedJourneyOperationResult(
    SharedJourneyOperationStatus Status,
    int? SharedJourneyId = null,
    string? ErrorMessage = null)
{
    public bool Succeeded => Status == SharedJourneyOperationStatus.Succeeded;

    /// <summary>
    /// Ejecuta la operación Success con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="null">Entrada utilizada por Success.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static SharedJourneyOperationResult Success(int? journeyId = null) =>
        new(SharedJourneyOperationStatus.Succeeded, journeyId);

    /// <summary>
    /// Ejecuta la operación NotFound con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static SharedJourneyOperationResult NotFound() =>
        new(SharedJourneyOperationStatus.NotFound);

    /// <summary>
    /// Ejecuta la operación Forbidden con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static SharedJourneyOperationResult Forbidden() =>
        new(SharedJourneyOperationStatus.Forbidden);

    /// <summary>
    /// Ejecuta la operación Invalid con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="message">Entrada utilizada por Invalid.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static SharedJourneyOperationResult Invalid(string message) =>
        new(SharedJourneyOperationStatus.ValidationFailed, ErrorMessage: message);

    /// <summary>
    /// Ejecuta la operación Conflict con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="message">Entrada utilizada por Conflict.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static SharedJourneyOperationResult Conflict(string message) =>
        new(SharedJourneyOperationStatus.Conflict, ErrorMessage: message);
}

/// <summary>
/// Tipo de contrato usado para representar datos o estados compartidos por el servicio y sus consumidores.
/// </summary>
public sealed record SharedJourneyFetchResult<T>(
    SharedJourneyOperationStatus Status,
    T? Data = default,
    string? ErrorMessage = null)
{
    public bool Succeeded => Status == SharedJourneyOperationStatus.Succeeded;
}

/// <summary>
/// Interfaz que define el contrato público de operaciones y resultados del componente, incluyendo estados de éxito, validación, conflicto, ausencia y autorización.
/// </summary>
public interface ISharedJourneyService
{
    Task<SharedJourneyIndexViewModel> GetIndexAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<SharedJourneyOperationResult> CreateAsync(
        Guid userId,
        CreateSharedJourneyViewModel model,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación GetDetailsAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="journeyId">Entrada exigida por el contrato de GetDetailsAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de GetDetailsAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de GetDetailsAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<SharedJourneyFetchResult<SharedJourneyDetailsViewModel>> GetDetailsAsync(
        int journeyId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación InviteAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="journeyId">Entrada exigida por el contrato de InviteAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de InviteAsync.</param>
    /// <param name="model">Entrada exigida por el contrato de InviteAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de InviteAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<SharedJourneyOperationResult> InviteAsync(
        int journeyId,
        Guid userId,
        InviteSharedJourneyMemberViewModel model,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación ChangeMemberRoleAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="journeyId">Entrada exigida por el contrato de ChangeMemberRoleAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de ChangeMemberRoleAsync.</param>
    /// <param name="memberUserId">Entrada exigida por el contrato de ChangeMemberRoleAsync.</param>
    /// <param name="role">Entrada exigida por el contrato de ChangeMemberRoleAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de ChangeMemberRoleAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<SharedJourneyOperationResult> ChangeMemberRoleAsync(
        int journeyId,
        Guid userId,
        Guid memberUserId,
        SharedJourneyRole role,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación RevokeInvitationAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="journeyId">Entrada exigida por el contrato de RevokeInvitationAsync.</param>
    /// <param name="userId">Entrada exigida por el contrato de RevokeInvitationAsync.</param>
    /// <param name="invitationId">Entrada exigida por el contrato de RevokeInvitationAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de RevokeInvitationAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<SharedJourneyOperationResult> RevokeInvitationAsync(
        int journeyId,
        Guid userId,
        int invitationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación AcceptInvitationAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="userId">Entrada exigida por el contrato de AcceptInvitationAsync.</param>
    /// <param name="invitationId">Entrada exigida por el contrato de AcceptInvitationAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de AcceptInvitationAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<SharedJourneyOperationResult> AcceptInvitationAsync(
        Guid userId,
        int invitationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación RejectInvitationAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="userId">Entrada exigida por el contrato de RejectInvitationAsync.</param>
    /// <param name="invitationId">Entrada exigida por el contrato de RejectInvitationAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de RejectInvitationAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<SharedJourneyOperationResult> RejectInvitationAsync(
        Guid userId,
        int invitationId,
        CancellationToken cancellationToken = default);
}
