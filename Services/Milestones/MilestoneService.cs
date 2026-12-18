using Microsoft.EntityFrameworkCore;
using Npgsql;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.Milestones;
using TimeCapsule.Services.Goals;

namespace TimeCapsule.Services.Milestones;

/// <summary>
/// Servicio transaccional de gestión de hitos integrado con el recálculo automático de progreso de Goals.
/// </summary>
public sealed class MilestoneService : IMilestoneService
{
    private readonly ApplicationDbContext _db;
    private readonly GoalAuthorizationService _authService;
    private readonly ILogger<MilestoneService> _logger;

    /// <summary>
    /// Ejecuta la operación MilestoneService con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="db">Entrada utilizada por MilestoneService.</param>
    /// <param name="authService">Entrada utilizada por MilestoneService.</param>
    /// <param name="logger">Entrada utilizada por MilestoneService.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public MilestoneService(
        ApplicationDbContext db,
        GoalAuthorizationService authService,
        ILogger<MilestoneService> logger)
    {
        _db = db;
        _authService = authService;
        _logger = logger;
    }

    /// <summary>
    /// Ejecuta la operación GetCreateContextAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="goalId">Entrada utilizada por GetCreateContextAsync.</param>
    /// <param name="userId">Entrada utilizada por GetCreateContextAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetCreateContextAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<GoalFetchResult<CreateMilestoneViewModel>> GetCreateContextAsync(
        int goalId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var goal = await _db.Goals
            .AsNoTracking()
            .Where(g => g.Id == goalId)
            .Select(g => new
            {
                g.Id,
                g.Title,
                g.OwnerId,
                g.SharedJourneyId,
                g.StartDate,
                g.ProgressMode
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (goal is null)
        {
            return new GoalFetchResult<CreateMilestoneViewModel>(GoalOperationStatus.NotFound);
        }

        var permissions = await _authService.GetPermissionsForGoalAsync(
            goal.OwnerId,
            goal.SharedJourneyId,
            userId,
            cancellationToken,
            goalId);

        if (!permissions.CanEdit)
        {
            return new GoalFetchResult<CreateMilestoneViewModel>(GoalOperationStatus.Forbidden);
        }

        return new GoalFetchResult<CreateMilestoneViewModel>(
            GoalOperationStatus.Succeeded,
            new CreateMilestoneViewModel
            {
                GoalId = goal.Id,
                GoalTitle = goal.Title,
                GoalStartDate = goal.StartDate,
                GoalProgressMode = goal.ProgressMode
            });
    }

    /// <summary>
    /// Ejecuta la operación CreateMilestoneAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="userId">Entrada utilizada por CreateMilestoneAsync.</param>
    /// <param name="model">Entrada utilizada por CreateMilestoneAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por CreateMilestoneAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<MilestoneOperationResult> CreateMilestoneAsync(
        Guid userId,
        CreateMilestoneViewModel model,
        CancellationToken cancellationToken = default)
    {
        var title = model.Title?.Trim() ?? string.Empty;
        if (title.Length < 2 || title.Length > 200)
        {
            return MilestoneOperationResult.ValidationFailed(
                "El título del hito debe tener entre 2 y 200 caracteres.",
                nameof(model.Title),
                model.GoalId);
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var goal = await _db.Goals.SingleOrDefaultAsync(g => g.Id == model.GoalId, cancellationToken);
        if (goal is null)
        {
            return MilestoneOperationResult.NotFound("El objetivo padre especificado no existe.");
        }

        var permissions = await _authService.GetPermissionsForGoalAsync(
            goal.OwnerId,
            goal.SharedJourneyId,
            userId,
            cancellationToken,
            model.GoalId);

        if (!permissions.CanEdit)
        {
            return MilestoneOperationResult.Forbidden();
        }

        if (model.DueDate.HasValue && model.DueDate.Value < goal.StartDate)
        {
            return MilestoneOperationResult.ValidationFailed(
                $"La fecha límite del hito no puede ser anterior a la fecha de inicio del objetivo ({goal.StartDate:dd/MM/yyyy}).",
                nameof(model.DueDate),
                goal.Id);
        }

        var now = GoalProgressCalculator.UtcNowMicrosecond();
        var milestone = new Milestone
        {
            GoalId = goal.Id,
            Title = title,
            Description = NormalizeDescription(model.Description),
            DueDate = model.DueDate,
            Status = MilestoneStatus.Pending,
            CompletedAt = null,
            CreatedAt = now,
            UpdatedAt = now
        };

        _db.Milestones.Add(milestone);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);

            if (goal.ProgressMode == GoalProgressMode.Automatic)
            {
                await RecalculateGoalInsideTransactionAsync(goal, now, cancellationToken);
                await _db.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            _logger.LogInformation("Hito {MilestoneId} creado para objetivo {GoalId} por usuario {UserId}.", milestone.Id, goal.Id, userId);
            return MilestoneOperationResult.Ok(milestone.Id, goal.Id);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return MilestoneOperationResult.Conflict(
                "El objetivo fue modificado simultáneamente al crear el hito. Intenta nuevamente.",
                goalId: goal.Id);
        }
    }

    /// <summary>
    /// Ejecuta la operación GetMilestoneDetailsAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="milestoneId">Entrada utilizada por GetMilestoneDetailsAsync.</param>
    /// <param name="userId">Entrada utilizada por GetMilestoneDetailsAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetMilestoneDetailsAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<GoalFetchResult<MilestoneDetailsViewModel>> GetMilestoneDetailsAsync(
        int milestoneId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var data = await _db.Milestones
            .AsNoTracking()
            .Where(m => m.Id == milestoneId)
            .Select(m => new
            {
                m.Id,
                m.GoalId,
                GoalTitle = m.Goal.Title,
                GoalOwnerId = m.Goal.OwnerId,
                GoalSharedJourneyId = m.Goal.SharedJourneyId,
                GoalProgressMode = m.Goal.ProgressMode,
                GoalProgress = m.Goal.Progress,
                SharedJourneyName = m.Goal.SharedJourney != null ? m.Goal.SharedJourney.Name : null,
                m.Title,
                m.Description,
                m.Status,
                m.DueDate,
                m.CreatedAt,
                m.UpdatedAt,
                m.CompletedAt,
                EvidenceCount = m.Evidences.Count()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (data is null)
        {
            return new GoalFetchResult<MilestoneDetailsViewModel>(GoalOperationStatus.NotFound);
        }

        var permissions = await _authService.GetPermissionsForGoalAsync(
            data.GoalOwnerId,
            data.GoalSharedJourneyId,
            userId,
            cancellationToken,
            data.GoalId);

        if (!permissions.CanView)
        {
            return new GoalFetchResult<MilestoneDetailsViewModel>(GoalOperationStatus.Forbidden);
        }

        return new GoalFetchResult<MilestoneDetailsViewModel>(
            GoalOperationStatus.Succeeded,
            new MilestoneDetailsViewModel
            {
                Id = data.Id,
                GoalId = data.GoalId,
                GoalTitle = data.GoalTitle,
                GoalProgressMode = data.GoalProgressMode,
                GoalProgress = data.GoalProgress,
                GoalIsShared = data.GoalSharedJourneyId.HasValue,
                SharedJourneyName = data.SharedJourneyName,
                Title = data.Title,
                Description = data.Description,
                Status = data.Status,
                DueDate = data.DueDate,
                CreatedAt = data.CreatedAt,
                UpdatedAt = data.UpdatedAt,
                CompletedAt = data.CompletedAt,
                CanEdit = permissions.CanEdit,
                CanDelete = permissions.CanDelete,
                EvidenceCount = data.EvidenceCount
            });
    }

    /// <summary>
    /// Ejecuta la operación GetMilestoneForEditAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="milestoneId">Entrada utilizada por GetMilestoneForEditAsync.</param>
    /// <param name="userId">Entrada utilizada por GetMilestoneForEditAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetMilestoneForEditAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<GoalFetchResult<EditMilestoneViewModel>> GetMilestoneForEditAsync(
        int milestoneId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var data = await _db.Milestones
            .AsNoTracking()
            .Where(m => m.Id == milestoneId)
            .Select(m => new
            {
                m.Id,
                m.GoalId,
                GoalTitle = m.Goal.Title,
                GoalOwnerId = m.Goal.OwnerId,
                GoalSharedJourneyId = m.Goal.SharedJourneyId,
                GoalStartDate = m.Goal.StartDate,
                GoalProgressMode = m.Goal.ProgressMode,
                m.Title,
                m.Description,
                m.DueDate,
                m.Status,
                m.UpdatedAt
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (data is null)
        {
            return new GoalFetchResult<EditMilestoneViewModel>(GoalOperationStatus.NotFound);
        }

        var permissions = await _authService.GetPermissionsForGoalAsync(
            data.GoalOwnerId,
            data.GoalSharedJourneyId,
            userId,
            cancellationToken,
            data.GoalId);

        if (!permissions.CanEdit)
        {
            return new GoalFetchResult<EditMilestoneViewModel>(GoalOperationStatus.Forbidden);
        }

        return new GoalFetchResult<EditMilestoneViewModel>(
            GoalOperationStatus.Succeeded,
            new EditMilestoneViewModel
            {
                Id = data.Id,
                GoalId = data.GoalId,
                GoalTitle = data.GoalTitle,
                GoalStartDate = data.GoalStartDate,
                GoalProgressMode = data.GoalProgressMode,
                Title = data.Title,
                Description = data.Description,
                DueDate = data.DueDate,
                Status = data.Status,
                ExpectedUpdatedAtTicks = data.UpdatedAt.UtcTicks
            });
    }

    /// <summary>
    /// Ejecuta la operación UpdateMilestoneAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="milestoneId">Entrada utilizada por UpdateMilestoneAsync.</param>
    /// <param name="userId">Entrada utilizada por UpdateMilestoneAsync.</param>
    /// <param name="model">Entrada utilizada por UpdateMilestoneAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por UpdateMilestoneAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<MilestoneOperationResult> UpdateMilestoneAsync(
        int milestoneId,
        Guid userId,
        EditMilestoneViewModel model,
        CancellationToken cancellationToken = default)
    {
        var title = model.Title?.Trim() ?? string.Empty;
        if (title.Length < 2 || title.Length > 200)
        {
            return MilestoneOperationResult.ValidationFailed(
                "El título del hito debe tener entre 2 y 200 caracteres.",
                nameof(model.Title));
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var milestone = await _db.Milestones
            .Include(m => m.Goal)
            .SingleOrDefaultAsync(m => m.Id == milestoneId, cancellationToken);

        if (milestone is null)
        {
            return MilestoneOperationResult.NotFound();
        }

        var goal = milestone.Goal;
        var permissions = await _authService.GetPermissionsForGoalAsync(
            goal.OwnerId,
            goal.SharedJourneyId,
            userId,
            cancellationToken,
            goal.Id);

        if (!permissions.CanEdit)
        {
            return MilestoneOperationResult.Forbidden();
        }

        if (model.ExpectedUpdatedAtTicks > 0)
        {
            if (milestone.UpdatedAt.UtcTicks != model.ExpectedUpdatedAtTicks)
            {
                return MilestoneOperationResult.Conflict(
                    "El hito fue modificado por otra operación. Recarga los datos antes de guardar.",
                    milestone.Id,
                    goal.Id);
            }

            _db.Entry(milestone).Property(m => m.UpdatedAt).OriginalValue =
                new DateTimeOffset(model.ExpectedUpdatedAtTicks, TimeSpan.Zero);
        }

        if (model.DueDate.HasValue && model.DueDate.Value < goal.StartDate)
        {
            return MilestoneOperationResult.ValidationFailed(
                $"La fecha límite del hito no puede ser anterior a la fecha de inicio del objetivo ({goal.StartDate:dd/MM/yyyy}).",
                nameof(model.DueDate),
                goal.Id);
        }

        var now = GoalProgressCalculator.UtcNowMicrosecond();
        milestone.Title = title;
        milestone.Description = NormalizeDescription(model.Description);
        milestone.DueDate = model.DueDate;
        milestone.UpdatedAt = now;

        if (goal.ProgressMode == GoalProgressMode.Automatic)
        {
            await RecalculateGoalInsideTransactionAsync(goal, now, cancellationToken);
        }

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return MilestoneOperationResult.Ok(milestone.Id, goal.Id);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return MilestoneOperationResult.Conflict(
                "El hito o su objetivo fueron modificados simultáneamente. Recarga antes de guardar.",
                milestone.Id,
                goal.Id);
        }
    }

    /// <summary>
    /// Ejecuta la operación ChangeStatusAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="milestoneId">Entrada utilizada por ChangeStatusAsync.</param>
    /// <param name="userId">Entrada utilizada por ChangeStatusAsync.</param>
    /// <param name="newStatus">Entrada utilizada por ChangeStatusAsync.</param>
    /// <param name="expectedUpdatedAtTicks">Entrada utilizada por ChangeStatusAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por ChangeStatusAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    /// <summary>
    /// Ejecuta la operación ChangeStatusAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="milestoneId">Entrada utilizada por ChangeStatusAsync.</param>
    /// <param name="userId">Entrada utilizada por ChangeStatusAsync.</param>
    /// <param name="newStatus">Entrada utilizada por ChangeStatusAsync.</param>
    /// <param name="expectedUpdatedAtTicks">Entrada utilizada por ChangeStatusAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por ChangeStatusAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<MilestoneOperationResult> ChangeStatusAsync(
        int milestoneId,
        Guid userId,
        MilestoneStatus newStatus,
        long? expectedUpdatedAtTicks,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(newStatus))
        {
            return MilestoneOperationResult.ValidationFailed("El estado del hito no es válido.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var milestone = await _db.Milestones
            .Include(m => m.Goal)
            .SingleOrDefaultAsync(m => m.Id == milestoneId, cancellationToken);

        if (milestone is null)
        {
            return MilestoneOperationResult.NotFound();
        }

        var goal = milestone.Goal;
        var permissions = await _authService.GetPermissionsForGoalAsync(
            goal.OwnerId,
            goal.SharedJourneyId,
            userId,
            cancellationToken,
            goal.Id);

        if (!permissions.CanEdit)
        {
            return MilestoneOperationResult.Forbidden();
        }

        if (expectedUpdatedAtTicks is > 0)
        {
            if (milestone.UpdatedAt.UtcTicks != expectedUpdatedAtTicks.Value)
            {
                return MilestoneOperationResult.Conflict(
                    "El estado del hito cambió por otra operación simultánea. Recarga antes de continuar.",
                    milestone.Id,
                    goal.Id);
            }

            _db.Entry(milestone).Property(m => m.UpdatedAt).OriginalValue =
                new DateTimeOffset(expectedUpdatedAtTicks.Value, TimeSpan.Zero);
        }

        var now = GoalProgressCalculator.UtcNowMicrosecond();
        milestone.Status = newStatus;
        milestone.CompletedAt = newStatus == MilestoneStatus.Completed
            ? milestone.CompletedAt ?? now
            : null;
        milestone.UpdatedAt = now;

        try
        {
            await _db.SaveChangesAsync(cancellationToken);

            if (goal.ProgressMode == GoalProgressMode.Automatic)
            {
                await RecalculateGoalInsideTransactionAsync(goal, now, cancellationToken);
                await _db.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return MilestoneOperationResult.Ok(milestone.Id, goal.Id);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return MilestoneOperationResult.Conflict(
                "Conflicto de concurrencia al actualizar el hito y el progreso del objetivo. Recarga e intenta de nuevo.",
                milestone.Id,
                goal.Id);
        }
    }

    /// <summary>
    /// Ejecuta la operación GetMilestoneForDeleteAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="milestoneId">Entrada utilizada por GetMilestoneForDeleteAsync.</param>
    /// <param name="userId">Entrada utilizada por GetMilestoneForDeleteAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetMilestoneForDeleteAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<GoalFetchResult<DeleteMilestoneViewModel>> GetMilestoneForDeleteAsync(
        int milestoneId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var data = await _db.Milestones
            .AsNoTracking()
            .Where(m => m.Id == milestoneId)
            .Select(m => new
            {
                m.Id,
                m.GoalId,
                GoalTitle = m.Goal.Title,
                GoalOwnerId = m.Goal.OwnerId,
                GoalSharedJourneyId = m.Goal.SharedJourneyId,
                GoalProgressMode = m.Goal.ProgressMode,
                m.Title,
                m.Status,
                m.UpdatedAt,
                EvidenceCount = m.Evidences.Count()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (data is null)
        {
            return new GoalFetchResult<DeleteMilestoneViewModel>(GoalOperationStatus.NotFound);
        }

        var permissions = await _authService.GetPermissionsForGoalAsync(
            data.GoalOwnerId,
            data.GoalSharedJourneyId,
            userId,
            cancellationToken,
            data.GoalId);

        if (!permissions.CanDelete)
        {
            return new GoalFetchResult<DeleteMilestoneViewModel>(GoalOperationStatus.Forbidden);
        }

        return new GoalFetchResult<DeleteMilestoneViewModel>(
            GoalOperationStatus.Succeeded,
            new DeleteMilestoneViewModel
            {
                Id = data.Id,
                GoalId = data.GoalId,
                GoalTitle = data.GoalTitle,
                GoalProgressMode = data.GoalProgressMode,
                Title = data.Title,
                Status = data.Status,
                EvidenceCount = data.EvidenceCount,
                ExpectedUpdatedAtTicks = data.UpdatedAt.UtcTicks
            });
    }

    /// <summary>
    /// Ejecuta la operación DeleteMilestoneAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="milestoneId">Entrada utilizada por DeleteMilestoneAsync.</param>
    /// <param name="userId">Entrada utilizada por DeleteMilestoneAsync.</param>
    /// <param name="expectedUpdatedAtTicks">Entrada utilizada por DeleteMilestoneAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por DeleteMilestoneAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<MilestoneOperationResult> DeleteMilestoneAsync(
        int milestoneId,
        Guid userId,
        long? expectedUpdatedAtTicks,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var milestone = await _db.Milestones
            .Include(m => m.Goal)
            .SingleOrDefaultAsync(m => m.Id == milestoneId, cancellationToken);

        if (milestone is null)
        {
            return MilestoneOperationResult.NotFound();
        }

        var goal = milestone.Goal;
        var permissions = await _authService.GetPermissionsForGoalAsync(
            goal.OwnerId,
            goal.SharedJourneyId,
            userId,
            cancellationToken,
            goal.Id);

        if (!permissions.CanDelete)
        {
            return MilestoneOperationResult.Forbidden();
        }

        if (expectedUpdatedAtTicks is > 0)
        {
            if (milestone.UpdatedAt.UtcTicks != expectedUpdatedAtTicks.Value)
            {
                return MilestoneOperationResult.Conflict(
                    "El hito fue modificado concurrentemente. Recarga antes de eliminarlo.",
                    milestone.Id,
                    goal.Id);
            }

            _db.Entry(milestone).Property(m => m.UpdatedAt).OriginalValue =
                new DateTimeOffset(expectedUpdatedAtTicks.Value, TimeSpan.Zero);
        }

        var hasEvidences = await _db.Evidences.AnyAsync(e => e.MilestoneId == milestoneId, cancellationToken);
        if (hasEvidences)
        {
            return MilestoneOperationResult.Conflict(
                "No se puede eliminar este hito porque tiene evidencias adjuntas asociadas.",
                milestone.Id,
                goal.Id);
        }

        var now = GoalProgressCalculator.UtcNowMicrosecond();

        try
        {
            _db.Milestones.Remove(milestone);
            await _db.SaveChangesAsync(cancellationToken);

            if (goal.ProgressMode == GoalProgressMode.Automatic)
            {
                await RecalculateGoalInsideTransactionAsync(goal, now, cancellationToken);
                await _db.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            _logger.LogInformation("Hito {MilestoneId} eliminado del objetivo {GoalId} por usuario {UserId}.", milestoneId, goal.Id, userId);
            return MilestoneOperationResult.Ok(milestoneId, goal.Id);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return MilestoneOperationResult.Conflict(
                "Conflicto de concurrencia al eliminar el hito o recalcular el objetivo.",
                milestone.Id,
                goal.Id);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pgEx &&
            (pgEx.SqlState == PostgresErrorCodes.RestrictViolation || pgEx.SqlState == PostgresErrorCodes.ForeignKeyViolation))
        {
            await transaction.RollbackAsync(cancellationToken);
            return MilestoneOperationResult.Conflict(
                "No fue posible eliminar el hito porque existen registros dependientes en la base de datos.",
                milestone.Id,
                goal.Id);
        }
    }

    private async Task RecalculateGoalInsideTransactionAsync(
        Goal goal,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var counts = await _db.Milestones
            .Where(m => m.GoalId == goal.Id)
            .GroupBy(_ => 1)
            .Select(grp => new
            {
                Total = grp.Count(),
                Completed = grp.Count(m => m.Status == MilestoneStatus.Completed)
            })
            .SingleOrDefaultAsync(cancellationToken);

        var total = counts?.Total ?? 0;
        var completed = counts?.Completed ?? 0;

        GoalProgressCalculator.RecalculateAutomaticGoalState(goal, completed, total, now);
    }

    private static string? NormalizeDescription(string? description)
    {
        return string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }
}
