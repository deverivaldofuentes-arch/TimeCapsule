using Microsoft.EntityFrameworkCore;
using SkiaSharp;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Services.Media;

/// <summary>
/// Servicio de aplicación que implementa la lógica del dominio representado por ImageService. Coordina consultas y persistencia mediante las dependencias inyectadas y prepara resultados para los controladores.
/// </summary>
public sealed class ImageService : IImageService
{
    private const long MaxUploadBytes = 10 * 1024 * 1024;
    private const int MaxDimension = 4096;
    private const int MaxPixels = 16_000_000;

    private readonly ApplicationDbContext _db;
    private readonly ILogger<ImageService> _logger;

    /// <summary>
    /// Ejecuta la operación ImageService con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="db">Entrada utilizada por ImageService.</param>
    /// <param name="logger">Entrada utilizada por ImageService.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public ImageService(ApplicationDbContext db, ILogger<ImageService> logger)
    {
        _db = db;
        _logger = logger;
    }

    /// <summary>
    /// Ejecuta la operación UploadAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="ownerUserId">Entrada utilizada por UploadAsync.</param>
    /// <param name="file">Entrada utilizada por UploadAsync.</param>
    /// <param name="kind">Entrada utilizada por UploadAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por UploadAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<ImageOperationResult> UploadAsync(
        Guid ownerUserId,
        IFormFile file,
        ImageAssetKind kind,
        CancellationToken cancellationToken = default)
    {
        if (file.Length <= 0)
        {
            return new ImageOperationResult(false, "La imagen está vacía.");
        }

        if (file.Length > MaxUploadBytes)
        {
            return new ImageOperationResult(false, "La imagen no puede superar 10 MB.");
        }

        byte[] source;
        await using (var stream = file.OpenReadStream())
        {
            using var memory = new MemoryStream();
            await stream.CopyToAsync(memory, cancellationToken);
            source = memory.ToArray();
        }

        if (!LooksLikeJpegOrPng(source))
        {
            return new ImageOperationResult(false, "El archivo no contiene una imagen JPG, JPEG o PNG válida.");
        }

        SKBitmap bitmap;
        try
        {
            bitmap = SKBitmap.Decode(source);
        }
        catch
        {
            return new ImageOperationResult(false, "No fue posible decodificar la imagen.");
        }

        using (bitmap)
        {
            if (bitmap.Width <= 0 || bitmap.Height <= 0)
            {
                return new ImageOperationResult(false, "La imagen no contiene dimensiones válidas.");
            }

            if (bitmap.Width > MaxDimension ||
                bitmap.Height > MaxDimension ||
                (long)bitmap.Width * bitmap.Height > MaxPixels)
            {
                return new ImageOperationResult(false,
                    "La imagen supera el límite de 4096 por 4096 píxeles.");
            }

            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Webp, 82);
            if (data is null)
            {
                return new ImageOperationResult(false, "No fue posible convertir la imagen a WebP.");
            }

            var webp = data.ToArray();
            if (webp.Length == 0 ||
                webp.Length > 5 * 1024 * 1024 ||
                webp.Take(4).SequenceEqual(new byte[] { 0x52, 0x49, 0x46, 0x46 }) == false)
            {
                return new ImageOperationResult(false, "La imagen WebP generada no es válida.");
            }

            var asset = new ImageAsset
            {
                Id = Guid.NewGuid(),
                OwnerUserId = ownerUserId,
                Kind = kind,
                Content = webp,
                MimeType = "image/webp",
                Extension = "webp",
                SizeBytes = webp.Length,
                Width = bitmap.Width,
                Height = bitmap.Height,
                UploadedAt = DateTimeOffset.UtcNow
            };

            await _db.ImageAssets.AddAsync(asset, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation(
                "Usuario {UserId} cargó una imagen WebP {ImageId} con tamaño {Width}x{Height}.",
                ownerUserId,
                asset.Id,
                asset.Width,
                asset.Height);

            return new ImageOperationResult(true, Asset: asset);
        }
    }

    /// <summary>
    /// Ejecuta la operación DeleteOwnedAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Persiste los cambios mediante Entity Framework Core al invocar SaveChangesAsync.
    /// </summary>
    /// <param name="ownerUserId">Entrada utilizada por DeleteOwnedAsync.</param>
    /// <param name="imageId">Entrada utilizada por DeleteOwnedAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por DeleteOwnedAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<bool> DeleteOwnedAsync(
        Guid ownerUserId,
        Guid imageId,
        CancellationToken cancellationToken = default)
    {
        var asset = await _db.ImageAssets
            .FirstOrDefaultAsync(i =>
                i.Id == imageId &&
                i.OwnerUserId == ownerUserId,
                cancellationToken);
        if (asset is null)
        {
            return false;
        }

        _db.ImageAssets.Remove(asset);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static bool LooksLikeJpegOrPng(byte[] content)
    {
        if (content.Length < 12)
        {
            return false;
        }

        var jpeg = content.Length >= 3 &&
                   content[0] == 0xFF &&
                   content[1] == 0xD8 &&
                   content[2] == 0xFF;
        var png = content[0] == 0x89 &&
                  content[1] == 0x50 &&
                  content[2] == 0x4E &&
                  content[3] == 0x47 &&
                  content[4] == 0x0D &&
                  content[5] == 0x0A &&
                  content[6] == 0x1A &&
                  content[7] == 0x0A;
        return jpeg || png;
    }
}
