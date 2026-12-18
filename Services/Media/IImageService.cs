using Microsoft.AspNetCore.Http;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Services.Media;

/// <summary>
/// Tipo de contrato usado para representar datos o estados compartidos por el servicio y sus consumidores.
/// </summary>
public sealed record ImageOperationResult(
    bool Succeeded,
    string? ErrorMessage = null,
    ImageAsset? Asset = null);

/// <summary>
/// Interfaz que define el contrato público de operaciones y resultados del componente, incluyendo estados de éxito, validación, conflicto, ausencia y autorización.
/// </summary>
public interface IImageService
{
    Task<ImageOperationResult> UploadAsync(
        Guid ownerUserId,
        IFormFile file,
        ImageAssetKind kind,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Contrato que ejecuta la operación DeleteOwnedAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="ownerUserId">Entrada exigida por el contrato de DeleteOwnedAsync.</param>
    /// <param name="imageId">Entrada exigida por el contrato de DeleteOwnedAsync.</param>
    /// <param name="cancellationToken">Entrada exigida por el contrato de DeleteOwnedAsync.</param>
    /// <returns>Resultado definido por el contrato; puede representar éxito, validación, conflicto, ausencia o autorización.</returns>
    Task<bool> DeleteOwnedAsync(
        Guid ownerUserId,
        Guid imageId,
        CancellationToken cancellationToken = default);
}
