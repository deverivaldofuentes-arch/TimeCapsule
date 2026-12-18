using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeCapsule.Data;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Controllers;

[Route("media")]
public sealed class MediaController : Controller
{
    private readonly ApplicationDbContext _db;

    public MediaController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Client, NoStore = false)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var asset = await _db.ImageAssets
            .AsNoTracking()
            .SingleOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (asset is null)
        {
            return NotFound();
        }

        if (asset.Kind is ImageAssetKind.ProfilePhoto or ImageAssetKind.ProfileCover)
        {
            var isPublic = await _db.Users
                .AsNoTracking()
                .AnyAsync(u =>
                    u.PublicProfileEnabled &&
                    ((asset.Kind == ImageAssetKind.ProfilePhoto &&
                      u.ProfilePhotoImageId == asset.Id) ||
                     (asset.Kind == ImageAssetKind.ProfileCover &&
                      u.ProfileCoverImageId == asset.Id)),
                    cancellationToken);
            if (isPublic)
            {
                return File(asset.Content, "image/webp");
            }
        }

        if (!TryGetCurrentUserId(out var userId) || asset.OwnerUserId != userId)
        {
            return StatusCode(StatusCodes.Status404NotFound);
        }

        Response.Headers.CacheControl = "private, max-age=300";
        return File(asset.Content, "image/webp");
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out userId);
    }
}
