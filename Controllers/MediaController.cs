using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeCapsule.Data;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Controllers;

[Route("media")]
/// <summary>
/// Controlador MVC que expone las operaciones HTTP del ámbito media y traduce los datos y resultados a vistas, redirecciones o respuestas HTTP.
/// </summary>
public sealed class MediaController : Controller
{
    private readonly ApplicationDbContext _db;

    /// <summary>
    /// Ejecuta la operación MediaController con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="db">Entrada utilizada por MediaController.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public MediaController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Client, NoStore = false)]
    /// <summary>
    /// Consulta y devuelve el recurso solicitado. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por Get.</param>
    /// <param name="cancellationToken">Entrada utilizada por Get.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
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
