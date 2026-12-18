using Microsoft.AspNetCore.Http;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Services.Media;

public sealed record ImageOperationResult(
    bool Succeeded,
    string? ErrorMessage = null,
    ImageAsset? Asset = null);

public interface IImageService
{
    Task<ImageOperationResult> UploadAsync(
        Guid ownerUserId,
        IFormFile file,
        ImageAssetKind kind,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteOwnedAsync(
        Guid ownerUserId,
        Guid imageId,
        CancellationToken cancellationToken = default);
}
