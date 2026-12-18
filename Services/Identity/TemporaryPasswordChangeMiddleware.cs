using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;

namespace TimeCapsule.Services.Identity;

/// <summary>
/// Middleware HTTP que controla el acceso mientras la contraseña temporal debe ser sustituida.
/// </summary>
public sealed class TemporaryPasswordChangeMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TemporaryPasswordChangeMiddleware> _logger;

    /// <summary>
    /// Ejecuta la operación TemporaryPasswordChangeMiddleware con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="next">Entrada utilizada por TemporaryPasswordChangeMiddleware.</param>
    /// <param name="logger">Entrada utilizada por TemporaryPasswordChangeMiddleware.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public TemporaryPasswordChangeMiddleware(
        RequestDelegate next,
        ILogger<TemporaryPasswordChangeMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    /// <summary>
    /// Intercepta la petición HTTP y aplica el control temporal de cambio de contraseña.
    /// </summary>
    /// <param name="context">Entrada utilizada por InvokeAsync.</param>
    /// <param name="db">Entrada utilizada por InvokeAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task InvokeAsync(HttpContext context, ApplicationDbContext db)
    {
        if (context.User.Identity?.IsAuthenticated != true ||
            !Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            await _next(context);
            return;
        }

        var user = await db.Users
            .AsNoTracking()
            .Where(item => item.Id == userId)
            .Select(item => new
            {
                item.RequiresPasswordChange,
                item.TemporaryPasswordExpiresAt
            })
            .SingleOrDefaultAsync(context.RequestAborted);

        if (user is null || !user.RequiresPasswordChange)
        {
            await _next(context);
            return;
        }

        if (user.TemporaryPasswordExpiresAt is null ||
            user.TemporaryPasswordExpiresAt <= DateTimeOffset.UtcNow)
        {
            _logger.LogInformation("An expired temporary-password session was signed out.");
            await context.SignOutAsync(IdentityConstants.ApplicationScheme);
            context.Response.Redirect("/Account/Login?temporaryPasswordExpired=true");
            return;
        }

        var path = context.Request.Path;
        if (path.Equals("/favicon.ico", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWithSegments("/css", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWithSegments("/js", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWithSegments("/lib", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWithSegments("/Account/ChangeTemporaryPassword", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWithSegments("/Account/Logout", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWithSegments("/Account/AccessDenied", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        context.Response.Redirect("/Account/ChangeTemporaryPassword");
    }
}
