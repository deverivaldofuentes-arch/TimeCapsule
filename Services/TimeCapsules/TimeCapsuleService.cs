using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.TimeCapsules;
using TimeCapsule.Services.Time;
using TimeCapsuleEntity = TimeCapsule.Models.Entities.TimeCapsule;

namespace TimeCapsule.Services.TimeCapsules;

/// <summary>
/// Servicio de aplicación que implementa la lógica del dominio representado por TimeCapsuleService. Coordina consultas y persistencia mediante las dependencias inyectadas y prepara resultados para los controladores.
/// </summary>
public sealed class TimeCapsuleService : ITimeCapsuleService
{
    private readonly ApplicationDbContext _db;

    /// <summary>
    /// Ejecuta la operación TimeCapsuleService con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="db">Entrada utilizada por TimeCapsuleService.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public TimeCapsuleService(ApplicationDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Ejecuta la operación GetIndexAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="userId">Entrada utilizada por GetIndexAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetIndexAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<TimeCapsuleIndexViewModel> GetIndexAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var timeZoneId = await GetUserTimeZoneIdAsync(userId, cancellationToken);
        var capsules = await _db.TimeCapsules
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.OpeningDate)
            .Select(c => new
            {
                c.Id,
                c.Title,
                c.CreatedAt,
                c.OpeningDate,
                c.OpenedAt,
                c.Status
            })
            .ToListAsync(cancellationToken);

        return new TimeCapsuleIndexViewModel
        {
            Capsules = capsules.Select(c => new TimeCapsuleListItemViewModel
            {
                Id = c.Id,
                Title = c.Title,
                CreatedAtLocal = UserTimeZoneConverter.ToLocal(c.CreatedAt, timeZoneId),
                OpeningDateLocal = UserTimeZoneConverter.ToLocal(c.OpeningDate, timeZoneId),
                Status = c.OpenedAt.HasValue
                    ? TimeCapsuleStatus.Opened
                    : c.OpeningDate <= now
                        ? TimeCapsuleStatus.Available
                        : TimeCapsuleStatus.Sealed
            }).ToArray()
        };
    }

    /// <summary>
    /// Ejecuta la operación GetCreateModelAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="userId">Entrada utilizada por GetCreateModelAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetCreateModelAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<TimeCapsuleFormViewModel> GetCreateModelAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var timeZoneId = await GetUserTimeZoneIdAsync(userId, cancellationToken);
        var localDefault = UserTimeZoneConverter.ToLocal(DateTimeOffset.UtcNow.AddDays(1), timeZoneId);
        return new TimeCapsuleFormViewModel
        {
            OpeningDateLocal = localDefault.DateTime,
            AvailableGoals = await GetAvailableGoalsAsync(userId, cancellationToken)
        };
    }

    /// <summary>
    /// Ejecuta la operación CreateAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Aplica cambios al conjunto de entidades y los persiste según el flujo de la implementación.
    /// </summary>
    /// <param name="userId">Entrada utilizada por CreateAsync.</param>
    /// <param name="model">Entrada utilizada por CreateAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por CreateAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<TimeCapsuleOperationResult> CreateAsync(
        Guid userId,
        TimeCapsuleFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(model.Title) || string.IsNullOrWhiteSpace(model.Content))
        {
            return Invalid("El título y el mensaje son obligatorios.");
        }

        if (model.Title.Trim().Length > 200)
        {
            return Invalid("El título no puede superar 200 caracteres.");
        }

        var timeZoneId = await GetUserTimeZoneIdAsync(userId, cancellationToken);
        if (!UserTimeZoneConverter.TryToUtc(model.OpeningDateLocal, timeZoneId, out var openingDate))
        {
            return Invalid("La hora elegida no existe o es ambigua en tu zona horaria.");
        }

        var now = DateTimeOffset.UtcNow;
        if (openingDate <= now)
        {
            return Invalid("La fecha de apertura debe ser futura.");
        }

        if (model.GoalId.HasValue)
        {
            var personalGoalExists = await _db.Goals.AnyAsync(
                g => g.Id == model.GoalId.Value &&
                    g.OwnerId == userId &&
                    g.SharedJourneyId == null,
                cancellationToken);
            if (!personalGoalExists)
            {
                return Invalid("Solo puedes asociar una cápsula personal a uno de tus objetivos personales.");
            }
        }

        var capsule = new TimeCapsuleEntity
        {
            UserId = userId,
            SharedJourneyId = null,
            GoalId = model.GoalId,
            Title = model.Title.Trim(),
            Content = model.Content.Trim(),
            CreatedAt = now,
            OpeningDate = openingDate,
            Status = TimeCapsuleStatus.Sealed
        };

        _db.TimeCapsules.Add(capsule);
        await _db.SaveChangesAsync(cancellationToken);
        return new TimeCapsuleOperationResult(TimeCapsuleOperationStatus.Succeeded, capsule.Id);
    }

    /// <summary>
    /// Ejecuta la operación GetDetailsAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="capsuleId">Entrada utilizada por GetDetailsAsync.</param>
    /// <param name="userId">Entrada utilizada por GetDetailsAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetDetailsAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<TimeCapsuleFetchResult<TimeCapsuleDetailsViewModel>> GetDetailsAsync(
        int capsuleId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var capsule = await _db.TimeCapsules
            .Where(c => c.Id == capsuleId && c.UserId == userId)
            .Select(c => new
            {
                c.Id,
                c.Title,
                c.CreatedAt,
                c.OpeningDate,
                c.OpenedAt,
                c.Status,
                c.GoalId,
                GoalTitle = c.Goal != null ? c.Goal.Title : null
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (capsule is null)
        {
            return new TimeCapsuleFetchResult<TimeCapsuleDetailsViewModel>(
                TimeCapsuleOperationStatus.NotFound);
        }

        var now = DateTimeOffset.UtcNow;
        var status = capsule.OpenedAt.HasValue
            ? TimeCapsuleStatus.Opened
            : capsule.OpeningDate <= now
                ? TimeCapsuleStatus.Available
                : TimeCapsuleStatus.Sealed;

        if (status != capsule.Status)
        {
            await _db.TimeCapsules
                .Where(c => c.Id == capsuleId && c.UserId == userId && c.OpenedAt == null)
                .ExecuteUpdateAsync(
                    updates => updates.SetProperty(c => c.Status, status),
                    cancellationToken);
        }

        var timeZoneId = await GetUserTimeZoneIdAsync(userId, cancellationToken);
        var content = status == TimeCapsuleStatus.Opened
            ? await _db.TimeCapsules
                .AsNoTracking()
                .Where(c => c.Id == capsuleId && c.UserId == userId && c.OpenedAt != null)
                .Select(c => c.Content)
                .SingleAsync(cancellationToken)
            : null;

        return new TimeCapsuleFetchResult<TimeCapsuleDetailsViewModel>(
            TimeCapsuleOperationStatus.Succeeded,
            new TimeCapsuleDetailsViewModel
            {
                Id = capsule.Id,
                Title = capsule.Title,
                CreatedAtLocal = UserTimeZoneConverter.ToLocal(capsule.CreatedAt, timeZoneId),
                OpeningDateLocal = UserTimeZoneConverter.ToLocal(capsule.OpeningDate, timeZoneId),
                OpenedAtLocal = capsule.OpenedAt.HasValue
                    ? UserTimeZoneConverter.ToLocal(capsule.OpenedAt.Value, timeZoneId)
                    : null,
                Status = status,
                Content = content,
                CanOpen = status == TimeCapsuleStatus.Available,
                GoalTitle = capsule.GoalTitle
            });
    }

    /// <summary>
    /// Ejecuta la operación OpenAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="capsuleId">Entrada utilizada por OpenAsync.</param>
    /// <param name="userId">Entrada utilizada por OpenAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por OpenAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<TimeCapsuleOperationResult> OpenAsync(
        int capsuleId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var updated = await _db.TimeCapsules
            .Where(c => c.Id == capsuleId && c.UserId == userId &&
                c.OpenedAt == null && c.OpeningDate <= now)
            .ExecuteUpdateAsync(
                updates => updates
                    .SetProperty(c => c.Status, TimeCapsuleStatus.Opened)
                    .SetProperty(c => c.OpenedAt, now),
                cancellationToken);

        if (updated > 0)
        {
            return new TimeCapsuleOperationResult(TimeCapsuleOperationStatus.Succeeded, capsuleId);
        }

        var capsule = await _db.TimeCapsules
            .AsNoTracking()
            .Where(c => c.Id == capsuleId && c.UserId == userId)
            .Select(c => new { c.OpenedAt, c.OpeningDate })
            .SingleOrDefaultAsync(cancellationToken);

        if (capsule is null)
        {
            return new TimeCapsuleOperationResult(TimeCapsuleOperationStatus.NotFound);
        }

        return capsule.OpenedAt.HasValue
            ? new TimeCapsuleOperationResult(TimeCapsuleOperationStatus.Succeeded, capsuleId)
            : Invalid("La cápsula todavía no está disponible para abrir.");
    }

    private async Task<IReadOnlyList<SelectListItem>> GetAvailableGoalsAsync(
        Guid userId,
        CancellationToken cancellationToken) =>
        await _db.Goals
            .AsNoTracking()
            .Where(g => g.OwnerId == userId && g.SharedJourneyId == null)
            .OrderBy(g => g.Title)
            .Select(g => new SelectListItem(g.Title, g.Id.ToString()))
            .ToListAsync(cancellationToken);

    private async Task<string> GetUserTimeZoneIdAsync(
        Guid userId,
        CancellationToken cancellationToken) =>
        await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.TimeZoneId)
            .SingleAsync(cancellationToken);

    private static TimeCapsuleOperationResult Invalid(string message) =>
        new(TimeCapsuleOperationStatus.ValidationFailed, ErrorMessage: message);
}
