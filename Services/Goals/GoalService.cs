using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.Goals;

namespace TimeCapsule.Services.Goals;

/// <summary>
/// Servicio de dominio y persistencia para el módulo Goals con soporte híbrido (Manual/Automatic) y concurrencia optimista.
/// </summary>
public sealed class GoalService : IGoalService
{
    private const int DefaultPageSize = 9;
    private const int MaxPageSize = 36;

    private readonly ApplicationDbContext _db;
    private readonly GoalAuthorizationService _authService;
    private readonly ILogger<GoalService> _logger;

    /// <summary>
    /// Ejecuta la operación GoalService con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="db">Entrada utilizada por GoalService.</param>
    /// <param name="authService">Entrada utilizada por GoalService.</param>
    /// <param name="logger">Entrada utilizada por GoalService.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public GoalService(
        ApplicationDbContext db,
        GoalAuthorizationService authService,
        ILogger<GoalService> logger)
    {
        _db = db;
        _authService = authService;
        _logger = logger;
    }

    /// <summary>
    /// Ejecuta la operación GetGoalsAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="userId">Entrada utilizada por GetGoalsAsync.</param>
    /// <param name="filter">Entrada utilizada por GetGoalsAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetGoalsAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<GoalListViewModel> GetGoalsAsync(
        Guid userId,
        GoalListFilterViewModel filter,
        CancellationToken cancellationToken = default)
    {
        var pageSize = filter.PageSize is >= 1 and <= MaxPageSize ? filter.PageSize : DefaultPageSize;
        var requestedPage = Math.Max(1, filter.Page);

        IQueryable<Goal> query = _db.Goals
            .AsNoTracking()
            .Where(g =>
                (g.SharedJourneyId == null && g.OwnerId == userId) ||
                (g.SharedJourneyId != null &&
                    (g.SharedJourney!.Members.Any(m => m.UserId == userId) ||
                     g.Participants.Any(p => p.UserId == userId))));

        query = filter.Scope switch
        {
            GoalScopeFilter.Personal => query.Where(g => g.SharedJourneyId == null),
            GoalScopeFilter.Shared => query.Where(g => g.SharedJourneyId != null),
            _ => query
        };

        if (filter.Status.HasValue && Enum.IsDefined(filter.Status.Value))
        {
            var status = filter.Status.Value;
            query = query.Where(g => g.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var escapedSearch = EscapeLikePattern(filter.Search.Trim());
            query = query.Where(g => EF.Functions.ILike(g.Title, $"%{escapedSearch}%", "\\"));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = totalCount == 0 ? 1 : (int)Math.Ceiling(totalCount / (double)pageSize);
        var currentPage = Math.Min(requestedPage, totalPages);

        IOrderedQueryable<Goal> orderedQuery = filter.Sort switch
        {
            GoalSortOption.CreatedAsc => query.OrderBy(g => g.CreatedAt).ThenBy(g => g.Id),
            GoalSortOption.TargetDateAsc => query.OrderBy(g => g.TargetDate == null).ThenBy(g => g.TargetDate).ThenBy(g => g.Id),
            GoalSortOption.ProgressDesc => query.OrderByDescending(g => g.Progress).ThenByDescending(g => g.Id),
            _ => query.OrderByDescending(g => g.CreatedAt).ThenByDescending(g => g.Id)
        };

        var rawItems = await orderedQuery
            .Skip((currentPage - 1) * pageSize)
            .Take(pageSize)
            .Select(g => new
            {
                g.Id,
                g.Title,
                g.Description,
                g.Status,
                g.ProgressMode,
                g.Progress,
                g.StartDate,
                g.TargetDate,
                g.CreatedAt,
                g.SharedJourneyId,
                SharedJourneyName = g.SharedJourney != null ? g.SharedJourney.Name : null,
                OwnerDisplayName = g.Owner.DisplayName,
                MilestoneCount = g.Milestones.Count(),
                CompletedMilestoneCount = g.Milestones.Count(m => m.Status == MilestoneStatus.Completed),
                CanEdit = g.SharedJourneyId == null
                    ? g.OwnerId == userId
                    : g.SharedJourney!.Members.Any(m => m.UserId == userId && (m.Role == SharedJourneyRole.Owner || m.Role == SharedJourneyRole.Editor)),
                CanDelete = g.SharedJourneyId == null
                    ? g.OwnerId == userId
                    : g.SharedJourney!.Members.Any(m => m.UserId == userId && m.Role == SharedJourneyRole.Owner)
            })
            .ToListAsync(cancellationToken);

        var items = rawItems.Select(x => new GoalListItemViewModel
        {
            Id = x.Id,
            Title = x.Title,
            DescriptionSummary = BuildSummary(x.Description, 140),
            Status = x.Status,
            ProgressMode = x.ProgressMode,
            Progress = x.Progress,
            StartDate = x.StartDate,
            TargetDate = x.TargetDate,
            CreatedAt = x.CreatedAt,
            IsShared = x.SharedJourneyId.HasValue,
            SharedJourneyId = x.SharedJourneyId,
            SharedJourneyName = x.SharedJourneyName,
            OwnerDisplayName = x.OwnerDisplayName,
            MilestoneCount = x.MilestoneCount,
            CompletedMilestoneCount = x.CompletedMilestoneCount,
            CanEdit = x.CanEdit,
            CanDelete = x.CanDelete
        }).ToList();

        return new GoalListViewModel
        {
            Filter = new GoalListFilterViewModel
            {
                Search = filter.Search?.Trim(),
                Status = filter.Status,
                Scope = filter.Scope,
                Sort = filter.Sort,
                Page = currentPage,
                PageSize = pageSize
            },
            Items = items,
            TotalCount = totalCount,
            TotalPages = totalPages
        };
    }

    /// <summary>
    /// Ejecuta la operación GetWritableSharedJourneysAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="userId">Entrada utilizada por GetWritableSharedJourneysAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetWritableSharedJourneysAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IReadOnlyList<SelectListItem>> GetWritableSharedJourneysAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _db.SharedJourneyMembers
            .AsNoTracking()
            .Where(m =>
                m.UserId == userId &&
                (m.Role == SharedJourneyRole.Owner || m.Role == SharedJourneyRole.Editor) &&
                !m.SharedJourney.IsArchived)
            .OrderBy(m => m.SharedJourney.Name)
            .Select(m => new SelectListItem
            {
                Value = m.SharedJourneyId.ToString(),
                Text = m.SharedJourney.Name
            })
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación CreateGoalAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="userId">Entrada utilizada por CreateGoalAsync.</param>
    /// <param name="model">Entrada utilizada por CreateGoalAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por CreateGoalAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<GoalOperationResult> CreateGoalAsync(
        Guid userId,
        CreateGoalViewModel model,
        CancellationToken cancellationToken = default)
    {
        var title = model.Title?.Trim() ?? string.Empty;
        if (title.Length < 2 || title.Length > 200)
        {
            return GoalOperationResult.ValidationFailed(
                "El título debe tener entre 2 y 200 caracteres.",
                nameof(model.Title));
        }

        if (model.TargetDate.HasValue && model.TargetDate.Value < model.StartDate)
        {
            return GoalOperationResult.ValidationFailed(
                "La fecha objetivo no puede ser anterior a la fecha de inicio.",
                nameof(model.TargetDate));
        }

        if (!Enum.IsDefined(model.ProgressMode))
        {
            return GoalOperationResult.ValidationFailed(
                "El modo de progreso seleccionado no es válido.",
                nameof(model.ProgressMode));
        }

        int? resolvedJourneyId = null;
        if (model.IsShared)
        {
            if (!model.SharedJourneyId.HasValue)
            {
                return GoalOperationResult.ValidationFailed(
                    "Selecciona un recorrido compartido válido.",
                    nameof(model.SharedJourneyId));
            }

            var (exists, isMember, isArchived, canCreate) = await _authService.CanCreateInSharedJourneyAsync(
                model.SharedJourneyId.Value,
                userId,
                cancellationToken);

            if (!exists)
            {
                return GoalOperationResult.ValidationFailed(
                    "El recorrido compartido seleccionado no existe.",
                    nameof(model.SharedJourneyId));
            }

            if (!isMember)
            {
                return GoalOperationResult.Forbidden("No tienes permisos para crear objetivos en ese recorrido compartido.");
            }

            if (isArchived)
            {
                return GoalOperationResult.ValidationFailed(
                    "No se pueden crear objetivos en un recorrido compartido archivado.",
                    nameof(model.SharedJourneyId));
            }

            if (!canCreate)
            {
                return GoalOperationResult.Forbidden("No tienes permisos para crear objetivos en ese recorrido compartido.");
            }

            resolvedJourneyId = model.SharedJourneyId.Value;
        }

        var now = GoalProgressCalculator.UtcNowMicrosecond();
        var goal = new Goal
        {
            Title = title,
            Description = NormalizeDescription(model.Description),
            OwnerId = userId,
            SharedJourneyId = resolvedJourneyId,
            StartDate = model.StartDate,
            TargetDate = model.TargetDate,
            Status = GoalStatus.Active,
            ProgressMode = model.ProgressMode,
            Progress = 0,
            CreatedAt = now,
            UpdatedAt = now,
            CompletedAt = null
        };

        _db.Goals.Add(goal);
        await _db.SaveChangesAsync(cancellationToken);

        if (resolvedJourneyId.HasValue)
        {
            await _db.GoalParticipants.AddAsync(new GoalParticipant
            {
                GoalId = goal.Id,
                UserId = userId,
                Role = GoalParticipantRole.Owner,
                JoinedAt = now
            }, cancellationToken);

            await CreateSelectedInvitationsAsync(goal, userId, model.InvitedUserIds, model.InvitationRole, now, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
        }

        _logger.LogInformation("Objetivo {GoalId} creado por usuario {UserId} en modo {ProgressMode}.", goal.Id, userId, goal.ProgressMode);
        return GoalOperationResult.Ok(goal.Id);
    }

    /// <summary>
    /// Ejecuta la operación GetGoalDetailsAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="goalId">Entrada utilizada por GetGoalDetailsAsync.</param>
    /// <param name="userId">Entrada utilizada por GetGoalDetailsAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetGoalDetailsAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<GoalFetchResult<GoalDetailsViewModel>> GetGoalDetailsAsync(
        int goalId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var goalData = await _db.Goals
            .AsNoTracking()
            .Where(g => g.Id == goalId)
            .Select(g => new
            {
                g.Id,
                g.Title,
                g.Description,
                g.OwnerId,
                g.SharedJourneyId,
                g.Status,
                g.ProgressMode,
                g.Progress,
                g.StartDate,
                g.TargetDate,
                g.CreatedAt,
                g.UpdatedAt,
                g.CompletedAt,
                OwnerDisplayName = g.Owner.DisplayName,
                SharedJourneyName = g.SharedJourney != null ? g.SharedJourney.Name : null,
                MilestoneCount = g.Milestones.Count(),
                CompletedMilestoneCount = g.Milestones.Count(m => m.Status == MilestoneStatus.Completed),
                JournalEntryCount = g.JournalEntries.Count(),
                TimeCapsuleCount = g.TimeCapsules.Count(),
                Milestones = g.Milestones
                    .OrderBy(m => m.Status == MilestoneStatus.Pending ? 1
                        : m.Status == MilestoneStatus.InProgress ? 2 : 3)
                    .ThenBy(m => m.DueDate == null)
                    .ThenBy(m => m.DueDate)
                    .ThenBy(m => m.Id)
                    .Select(m => new GoalMilestoneSummaryViewModel
                    {
                        Id = m.Id,
                        Title = m.Title,
                        Description = m.Description,
                        DueDate = m.DueDate,
                        Status = m.Status,
                        CompletedAt = m.CompletedAt,
                        UpdatedAtTicks = m.UpdatedAt.UtcTicks
                    })
                    .ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (goalData is null)
        {
            return new GoalFetchResult<GoalDetailsViewModel>(GoalOperationStatus.NotFound);
        }

        var permissions = await _authService.GetPermissionsForGoalAsync(
            goalData.OwnerId,
            goalData.SharedJourneyId,
            userId,
            cancellationToken,
            goalData.Id);

        if (!permissions.CanView)
        {
            return new GoalFetchResult<GoalDetailsViewModel>(GoalOperationStatus.Forbidden);
        }

        var participants = await _db.GoalParticipants
            .AsNoTracking()
            .Where(p => p.GoalId == goalId)
            .Include(p => p.User)
            .OrderBy(p => p.JoinedAt)
            .Select(p => new GoalParticipantViewModel
            {
                UserId = p.UserId,
                DisplayName = p.User.DisplayName,
                Role = p.Role,
                JoinedAt = p.JoinedAt
            })
            .ToListAsync(cancellationToken);

        var invitations = await _db.GoalInvitations
            .AsNoTracking()
            .Where(i => i.GoalId == goalId)
            .Include(i => i.InvitedByUser)
            .Include(i => i.InvitedUser)
            .OrderByDescending(i => i.CreatedAt)
            .Take(20)
            .Select(i => new GoalInvitationViewModel
            {
                Id = i.Id,
                GoalId = i.GoalId,
                GoalTitle = goalData.Title,
                InvitedByName = i.InvitedByUser.DisplayName,
                InvitedByUserName = i.InvitedByUser.UserName ?? string.Empty,
                InvitedByEmail = i.InvitedByUser.Email ?? string.Empty,
                InvitedUserName = i.InvitedUser.UserName ?? string.Empty,
                InvitedUserEmail = i.InvitedUser.Email ?? string.Empty,
                Role = i.Role,
                Status = i.Status,
                CreatedAt = i.CreatedAt,
                ExpiresAt = i.ExpiresAt,
                RespondedAt = i.RespondedAt
            })
            .ToListAsync(cancellationToken);

        return new GoalFetchResult<GoalDetailsViewModel>(
            GoalOperationStatus.Succeeded,
            new GoalDetailsViewModel
            {
                Id = goalData.Id,
                Title = goalData.Title,
                Description = goalData.Description,
                Status = goalData.Status,
                ProgressMode = goalData.ProgressMode,
                Progress = goalData.Progress,
                StartDate = goalData.StartDate,
                TargetDate = goalData.TargetDate,
                CreatedAt = goalData.CreatedAt,
                UpdatedAt = goalData.UpdatedAt,
                CompletedAt = goalData.CompletedAt,
                OwnerDisplayName = goalData.OwnerDisplayName,
                IsShared = goalData.SharedJourneyId.HasValue,
                SharedJourneyId = goalData.SharedJourneyId,
                SharedJourneyName = goalData.SharedJourneyName,
                CurrentUserJourneyRole = permissions.JourneyRole,
                CanEdit = permissions.CanEdit,
                CanDelete = permissions.CanDelete,
                MilestoneCount = goalData.MilestoneCount,
                CompletedMilestoneCount = goalData.CompletedMilestoneCount,
                JournalEntryCount = goalData.JournalEntryCount,
                TimeCapsuleCount = goalData.TimeCapsuleCount,
                Milestones = goalData.Milestones,
                Participants = participants,
                Invitations = invitations
            });
    }

    /// <summary>
    /// Ejecuta la operación GetGoalForEditAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="goalId">Entrada utilizada por GetGoalForEditAsync.</param>
    /// <param name="userId">Entrada utilizada por GetGoalForEditAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetGoalForEditAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<GoalFetchResult<EditGoalViewModel>> GetGoalForEditAsync(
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
                g.Description,
                g.OwnerId,
                g.SharedJourneyId,
                SharedJourneyName = g.SharedJourney != null ? g.SharedJourney.Name : null,
                g.StartDate,
                g.TargetDate,
                g.Status,
                g.ProgressMode,
                g.Progress,
                g.UpdatedAt
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (goal is null)
        {
            return new GoalFetchResult<EditGoalViewModel>(GoalOperationStatus.NotFound);
        }

        var permissions = await _authService.GetPermissionsForGoalAsync(
            goal.OwnerId,
            goal.SharedJourneyId,
            userId,
            cancellationToken,
            goal.Id);

        if (!permissions.CanEdit)
        {
            return new GoalFetchResult<EditGoalViewModel>(GoalOperationStatus.Forbidden);
        }

        return new GoalFetchResult<EditGoalViewModel>(
            GoalOperationStatus.Succeeded,
            new EditGoalViewModel
            {
                Id = goal.Id,
                Title = goal.Title,
                Description = goal.Description,
                StartDate = goal.StartDate,
                TargetDate = goal.TargetDate,
                Status = goal.Status,
                ProgressMode = goal.ProgressMode,
                Progress = goal.Progress,
                ExpectedUpdatedAtTicks = goal.UpdatedAt.UtcTicks,
                IsShared = goal.SharedJourneyId.HasValue,
                SharedJourneyName = goal.SharedJourneyName
            });
    }

    /// <summary>
    /// Ejecuta la operación UpdateGoalAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="goalId">Entrada utilizada por UpdateGoalAsync.</param>
    /// <param name="userId">Entrada utilizada por UpdateGoalAsync.</param>
    /// <param name="model">Entrada utilizada por UpdateGoalAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por UpdateGoalAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<GoalOperationResult> UpdateGoalAsync(
        int goalId,
        Guid userId,
        EditGoalViewModel model,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var goal = await _db.Goals.SingleOrDefaultAsync(g => g.Id == goalId, cancellationToken);
        if (goal is null)
        {
            return GoalOperationResult.NotFound();
        }

        var permissions = await _authService.GetPermissionsForGoalAsync(
            goal.OwnerId,
            goal.SharedJourneyId,
            userId,
            cancellationToken,
            goal.Id);

        if (!permissions.CanEdit)
        {
            return GoalOperationResult.Forbidden();
        }

        if (model.ExpectedUpdatedAtTicks > 0)
        {
            if (goal.UpdatedAt.UtcTicks != model.ExpectedUpdatedAtTicks)
            {
                return GoalOperationResult.Conflict(
                    "El objetivo fue actualizado por otra operación. Recarga los datos antes de guardar.");
            }

            _db.Entry(goal).Property(g => g.UpdatedAt).OriginalValue =
                new DateTimeOffset(model.ExpectedUpdatedAtTicks, TimeSpan.Zero);
        }

        var title = model.Title?.Trim() ?? string.Empty;
        if (title.Length < 2 || title.Length > 200)
        {
            return GoalOperationResult.ValidationFailed(
                "El título debe tener entre 2 y 200 caracteres.",
                nameof(model.Title));
        }

        if (model.TargetDate.HasValue && model.TargetDate.Value < model.StartDate)
        {
            return GoalOperationResult.ValidationFailed(
                "La fecha objetivo no puede ser anterior a la fecha de inicio.",
                nameof(model.TargetDate));
        }

        if (model.StartDate > goal.StartDate &&
            await _db.Milestones.AnyAsync(
                m => m.GoalId == goalId && m.DueDate < model.StartDate,
                cancellationToken))
        {
            return GoalOperationResult.ValidationFailed(
                "La fecha de inicio no puede ser posterior a la fecha límite de un hito existente.",
                nameof(model.StartDate));
        }

        if (!Enum.IsDefined(model.Status))
        {
            return GoalOperationResult.ValidationFailed(
                "El estado seleccionado no es válido.",
                nameof(model.Status));
        }

        if (!Enum.IsDefined(model.ProgressMode))
        {
            return GoalOperationResult.ValidationFailed(
                "El modo de progreso seleccionado no es válido.",
                nameof(model.ProgressMode));
        }

        if (!IsTransitionAllowed(goal.Status, model.Status))
        {
            return GoalOperationResult.ValidationFailed(
                goal.Status == GoalStatus.Paused && model.Status == GoalStatus.Completed
                    ? "No puedes completar un objetivo pausado; reactívalo primero."
                    : $"No se permite cambiar directamente el estado de {FormatStatus(goal.Status)} a {FormatStatus(model.Status)}.",
                nameof(model.Status));
        }

        var now = GoalProgressCalculator.UtcNowMicrosecond();
        goal.Title = title;
        goal.Description = NormalizeDescription(model.Description);
        goal.StartDate = model.StartDate;
        goal.TargetDate = model.TargetDate;

        if (model.ProgressMode == GoalProgressMode.Automatic)
        {
            if (goal.ProgressMode == GoalProgressMode.Automatic && model.Progress != goal.Progress)
            {
                return GoalOperationResult.ValidationFailed(
                    "En modo Automático el progreso se calcula a partir de los hitos y no puede editarse manualmente.",
                    nameof(model.Progress));
            }

            var totalMilestones = await _db.Milestones.CountAsync(m => m.GoalId == goalId, cancellationToken);
            var completedMilestones = await _db.Milestones.CountAsync(
                m => m.GoalId == goalId && m.Status == MilestoneStatus.Completed,
                cancellationToken);

            if (model.Status == GoalStatus.Completed && (totalMilestones == 0 || completedMilestones < totalMilestones))
            {
                return GoalOperationResult.ValidationFailed(
                    "Un objetivo en modo Automático solo puede completarse cuando existe al menos un hito y todos están completados.",
                    nameof(model.Status));
            }

            if (goal.Status == GoalStatus.Completed &&
                model.Status == GoalStatus.Active &&
                totalMilestones > 0 &&
                completedMilestones == totalMilestones)
            {
                return GoalOperationResult.ValidationFailed(
                    "En modo Automático, reabre al menos un hito o cambia a modo Manual para reactivar este objetivo completado.",
                    nameof(model.Status));
            }

            goal.ProgressMode = GoalProgressMode.Automatic;
            goal.Status = model.Status;
            GoalProgressCalculator.RecalculateAutomaticGoalState(goal, completedMilestones, totalMilestones, now);
        }
        else
        {
            if (model.Progress < 0 || model.Progress > 100)
            {
                return GoalOperationResult.ValidationFailed(
                    "El progreso debe estar entre 0 y 100.",
                    nameof(model.Progress));
            }

            if (goal.Status == GoalStatus.Completed && model.Status == GoalStatus.Completed && model.Progress < 100)
            {
                return GoalOperationResult.ValidationFailed(
                    "No se puede reducir el progreso de un objetivo completado sin reactivarlo primero.",
                    nameof(model.Progress));
            }

            if (model.Status == GoalStatus.Completed && model.Progress != 100)
            {
                return GoalOperationResult.ValidationFailed(
                    "Un objetivo completado en modo Manual debe reflejar un progreso del 100%.",
                    nameof(model.Progress));
            }

            goal.ProgressMode = GoalProgressMode.Manual;
            goal.Status = model.Status;
            goal.Progress = model.Progress;
            goal.CompletedAt = model.Status == GoalStatus.Completed
                ? goal.CompletedAt ?? now
                : null;
            goal.UpdatedAt = now;
        }

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return GoalOperationResult.Ok(goal.Id);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return GoalOperationResult.Conflict(
                "El objetivo fue actualizado por otra operación simultánea. Recarga antes de guardar.");
        }
    }

    /// <summary>
    /// Ejecuta la operación UpdateProgressAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="goalId">Entrada utilizada por UpdateProgressAsync.</param>
    /// <param name="userId">Entrada utilizada por UpdateProgressAsync.</param>
    /// <param name="progress">Entrada utilizada por UpdateProgressAsync.</param>
    /// <param name="expectedUpdatedAtTicks">Entrada utilizada por UpdateProgressAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por UpdateProgressAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    /// <summary>
    /// Ejecuta la operación UpdateProgressAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="goalId">Entrada utilizada por UpdateProgressAsync.</param>
    /// <param name="userId">Entrada utilizada por UpdateProgressAsync.</param>
    /// <param name="progress">Entrada utilizada por UpdateProgressAsync.</param>
    /// <param name="expectedUpdatedAtTicks">Entrada utilizada por UpdateProgressAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por UpdateProgressAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<GoalOperationResult> UpdateProgressAsync(
        int goalId,
        Guid userId,
        int progress,
        long? expectedUpdatedAtTicks,
        CancellationToken cancellationToken = default)
    {
        if (progress < 0 || progress > 100)
        {
            return GoalOperationResult.ValidationFailed(
                "El progreso debe estar entre 0 y 100.",
                nameof(GoalProgressViewModel.Progress));
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var goal = await _db.Goals.SingleOrDefaultAsync(g => g.Id == goalId, cancellationToken);
        if (goal is null)
        {
            return GoalOperationResult.NotFound();
        }

        var permissions = await _authService.GetPermissionsForGoalAsync(
            goal.OwnerId,
            goal.SharedJourneyId,
            userId,
            cancellationToken,
            goal.Id);

        if (!permissions.CanUpdateProgress)
        {
            return GoalOperationResult.Forbidden();
        }

        if (expectedUpdatedAtTicks is > 0)
        {
            if (goal.UpdatedAt.UtcTicks != expectedUpdatedAtTicks.Value)
            {
                return GoalOperationResult.Conflict(
                    "El objetivo fue actualizado por otra operación. Recarga antes de modificar el progreso.");
            }

            _db.Entry(goal).Property(g => g.UpdatedAt).OriginalValue =
                new DateTimeOffset(expectedUpdatedAtTicks.Value, TimeSpan.Zero);
        }

        if (goal.ProgressMode == GoalProgressMode.Automatic)
        {
            return GoalOperationResult.ValidationFailed(
                "En modo Automático el progreso se calcula a partir de los hitos y no puede modificarse manualmente.");
        }

        if (goal.Status == GoalStatus.Completed && progress < 100)
        {
            return GoalOperationResult.ValidationFailed(
                "No se puede reducir el progreso de un objetivo completado sin reactivarlo primero.");
        }

        if (goal.Status == GoalStatus.Paused && progress == 100)
        {
            return GoalOperationResult.ValidationFailed(
                "Reactiva el objetivo antes de marcarlo al 100% como completado.");
        }

        var now = GoalProgressCalculator.UtcNowMicrosecond();
        goal.Progress = progress;
        if (progress == 100 && goal.Status == GoalStatus.Active)
        {
            goal.Status = GoalStatus.Completed;
            goal.CompletedAt = now;
        }

        goal.UpdatedAt = now;

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return GoalOperationResult.Ok(goal.Id);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return GoalOperationResult.Conflict(
                "El objetivo fue modificado concurrentemente. Recarga antes de actualizar el progreso.");
        }
    }

    /// <summary>
    /// Ejecuta la operación ChangeStatusAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="goalId">Entrada utilizada por ChangeStatusAsync.</param>
    /// <param name="userId">Entrada utilizada por ChangeStatusAsync.</param>
    /// <param name="newStatus">Entrada utilizada por ChangeStatusAsync.</param>
    /// <param name="expectedUpdatedAtTicks">Entrada utilizada por ChangeStatusAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por ChangeStatusAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    /// <summary>
    /// Ejecuta la operación ChangeStatusAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="goalId">Entrada utilizada por ChangeStatusAsync.</param>
    /// <param name="userId">Entrada utilizada por ChangeStatusAsync.</param>
    /// <param name="newStatus">Entrada utilizada por ChangeStatusAsync.</param>
    /// <param name="expectedUpdatedAtTicks">Entrada utilizada por ChangeStatusAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por ChangeStatusAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<GoalOperationResult> ChangeStatusAsync(
        int goalId,
        Guid userId,
        GoalStatus newStatus,
        long? expectedUpdatedAtTicks,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(newStatus))
        {
            return GoalOperationResult.ValidationFailed("El estado solicitado no es válido.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var goal = await _db.Goals.SingleOrDefaultAsync(g => g.Id == goalId, cancellationToken);
        if (goal is null)
        {
            return GoalOperationResult.NotFound();
        }

        var permissions = await _authService.GetPermissionsForGoalAsync(
            goal.OwnerId,
            goal.SharedJourneyId,
            userId,
            cancellationToken,
            goal.Id);

        if (!permissions.CanChangeStatus)
        {
            return GoalOperationResult.Forbidden();
        }

        if (expectedUpdatedAtTicks is > 0)
        {
            if (goal.UpdatedAt.UtcTicks != expectedUpdatedAtTicks.Value)
            {
                return GoalOperationResult.Conflict(
                    "El objetivo fue actualizado por otra operación. Recarga antes de cambiar el estado.");
            }

            _db.Entry(goal).Property(g => g.UpdatedAt).OriginalValue =
                new DateTimeOffset(expectedUpdatedAtTicks.Value, TimeSpan.Zero);
        }

        if (!IsTransitionAllowed(goal.Status, newStatus))
        {
            return GoalOperationResult.ValidationFailed(
                goal.Status == GoalStatus.Paused && newStatus == GoalStatus.Completed
                    ? "No puedes completar un objetivo pausado; reactívalo primero."
                    : $"No se permite cambiar directamente el estado de {FormatStatus(goal.Status)} a {FormatStatus(newStatus)}.");
        }

        var now = GoalProgressCalculator.UtcNowMicrosecond();

        if (newStatus == GoalStatus.Completed)
        {
            if (goal.ProgressMode == GoalProgressMode.Automatic)
            {
                var totalMilestones = await _db.Milestones.CountAsync(m => m.GoalId == goalId, cancellationToken);
                var completedMilestones = await _db.Milestones.CountAsync(
                    m => m.GoalId == goalId && m.Status == MilestoneStatus.Completed,
                    cancellationToken);

                if (totalMilestones == 0 || completedMilestones < totalMilestones)
                {
                    return GoalOperationResult.ValidationFailed(
                        "En modo Automático el objetivo solo puede completarse si tiene al menos un hito y todos están completados.");
                }

                goal.Progress = 100;
            }
            else if (goal.Progress != 100)
            {
                return GoalOperationResult.ValidationFailed(
                    "En modo Manual el objetivo solo puede completarse cuando el progreso alcanza el 100%.");
            }

            goal.Status = GoalStatus.Completed;
            goal.CompletedAt ??= now;
        }
        else
        {
            if (goal.ProgressMode == GoalProgressMode.Automatic &&
                goal.Status == GoalStatus.Completed &&
                newStatus == GoalStatus.Active)
            {
                var totalMilestones = await _db.Milestones.CountAsync(m => m.GoalId == goalId, cancellationToken);
                var completedMilestones = await _db.Milestones.CountAsync(
                    m => m.GoalId == goalId && m.Status == MilestoneStatus.Completed,
                    cancellationToken);

                if (totalMilestones > 0 && completedMilestones == totalMilestones)
                {
                    return GoalOperationResult.ValidationFailed(
                        "En modo Automático todos los hitos están completados. Reabre un hito o cambia a modo Manual para reactivar.");
                }
            }

            if (goal.ProgressMode == GoalProgressMode.Automatic &&
                goal.Status == GoalStatus.Paused &&
                newStatus == GoalStatus.Active)
            {
                var totalMilestones = await _db.Milestones.CountAsync(m => m.GoalId == goalId, cancellationToken);
                var completedMilestones = await _db.Milestones.CountAsync(
                    m => m.GoalId == goalId && m.Status == MilestoneStatus.Completed,
                    cancellationToken);

                GoalProgressCalculator.ReactivateAutomaticGoalState(
                    goal,
                    completedMilestones,
                    totalMilestones,
                    now);
            }
            else
            {
                goal.Status = newStatus;
                goal.CompletedAt = null;
            }
        }

        goal.UpdatedAt = now;

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return GoalOperationResult.Ok(goal.Id);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return GoalOperationResult.Conflict(
                "El objetivo fue modificado concurrentemente. Recarga antes de cambiar el estado.");
        }
    }

    /// <summary>
    /// Ejecuta la operación ChangeProgressModeAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="goalId">Entrada utilizada por ChangeProgressModeAsync.</param>
    /// <param name="userId">Entrada utilizada por ChangeProgressModeAsync.</param>
    /// <param name="newMode">Entrada utilizada por ChangeProgressModeAsync.</param>
    /// <param name="expectedUpdatedAtTicks">Entrada utilizada por ChangeProgressModeAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por ChangeProgressModeAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    /// <summary>
    /// Ejecuta la operación ChangeProgressModeAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="goalId">Entrada utilizada por ChangeProgressModeAsync.</param>
    /// <param name="userId">Entrada utilizada por ChangeProgressModeAsync.</param>
    /// <param name="newMode">Entrada utilizada por ChangeProgressModeAsync.</param>
    /// <param name="expectedUpdatedAtTicks">Entrada utilizada por ChangeProgressModeAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por ChangeProgressModeAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<GoalOperationResult> ChangeProgressModeAsync(
        int goalId,
        Guid userId,
        GoalProgressMode newMode,
        long? expectedUpdatedAtTicks,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(newMode))
        {
            return GoalOperationResult.ValidationFailed("El modo de progreso solicitado no es válido.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var goal = await _db.Goals.SingleOrDefaultAsync(g => g.Id == goalId, cancellationToken);
        if (goal is null)
        {
            return GoalOperationResult.NotFound();
        }

        var permissions = await _authService.GetPermissionsForGoalAsync(
            goal.OwnerId,
            goal.SharedJourneyId,
            userId,
            cancellationToken,
            goal.Id);

        if (!permissions.CanEdit)
        {
            return GoalOperationResult.Forbidden();
        }

        if (expectedUpdatedAtTicks is > 0)
        {
            if (goal.UpdatedAt.UtcTicks != expectedUpdatedAtTicks.Value)
            {
                return GoalOperationResult.Conflict(
                    "El objetivo fue actualizado por otra operación. Recarga antes de cambiar el modo de progreso.");
            }

            _db.Entry(goal).Property(g => g.UpdatedAt).OriginalValue =
                new DateTimeOffset(expectedUpdatedAtTicks.Value, TimeSpan.Zero);
        }

        if (goal.ProgressMode == newMode)
        {
            return GoalOperationResult.Ok(goal.Id);
        }

        var now = GoalProgressCalculator.UtcNowMicrosecond();
        if (newMode == GoalProgressMode.Manual)
        {
            goal.ProgressMode = GoalProgressMode.Manual;
            goal.UpdatedAt = now;
        }
        else
        {
            var totalMilestones = await _db.Milestones.CountAsync(m => m.GoalId == goalId, cancellationToken);
            var completedMilestones = await _db.Milestones.CountAsync(
                m => m.GoalId == goalId && m.Status == MilestoneStatus.Completed,
                cancellationToken);

            goal.ProgressMode = GoalProgressMode.Automatic;
            GoalProgressCalculator.RecalculateAutomaticGoalState(goal, completedMilestones, totalMilestones, now);
        }

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return GoalOperationResult.Ok(goal.Id);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return GoalOperationResult.Conflict(
                "El objetivo fue modificado concurrentemente al cambiar el modo de progreso. Recarga e intenta de nuevo.");
        }
    }

    /// <summary>
    /// Ejecuta la operación GetGoalForDeleteAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="goalId">Entrada utilizada por GetGoalForDeleteAsync.</param>
    /// <param name="userId">Entrada utilizada por GetGoalForDeleteAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetGoalForDeleteAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<GoalFetchResult<DeleteGoalViewModel>> GetGoalForDeleteAsync(
        int goalId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var data = await _db.Goals
            .AsNoTracking()
            .Where(g => g.Id == goalId)
            .Select(g => new
            {
                g.Id,
                g.Title,
                g.OwnerId,
                g.SharedJourneyId,
                SharedJourneyName = g.SharedJourney != null ? g.SharedJourney.Name : null,
                g.Status,
                g.ProgressMode,
                g.Progress,
                MilestoneCount = g.Milestones.Count(),
                JournalEntryCount = g.JournalEntries.Count(),
                TimeCapsuleCount = g.TimeCapsules.Count()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (data is null)
        {
            return new GoalFetchResult<DeleteGoalViewModel>(GoalOperationStatus.NotFound);
        }

        var permissions = await _authService.GetPermissionsForGoalAsync(
            data.OwnerId,
            data.SharedJourneyId,
            userId,
            cancellationToken,
            data.Id);

        if (!permissions.CanDelete)
        {
            return new GoalFetchResult<DeleteGoalViewModel>(GoalOperationStatus.Forbidden);
        }

        return new GoalFetchResult<DeleteGoalViewModel>(
            GoalOperationStatus.Succeeded,
            new DeleteGoalViewModel
            {
                Id = data.Id,
                Title = data.Title,
                Status = data.Status,
                ProgressMode = data.ProgressMode,
                Progress = data.Progress,
                IsShared = data.SharedJourneyId.HasValue,
                SharedJourneyName = data.SharedJourneyName,
                MilestoneCount = data.MilestoneCount,
                JournalEntryCount = data.JournalEntryCount,
                TimeCapsuleCount = data.TimeCapsuleCount
            });
    }

    /// <summary>
    /// Ejecuta la operación DeleteGoalAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Persiste los cambios mediante Entity Framework Core al invocar SaveChangesAsync. Comprueba permisos antes de ejecutar efectos.
    /// </summary>
    /// <param name="goalId">Entrada utilizada por DeleteGoalAsync.</param>
    /// <param name="userId">Entrada utilizada por DeleteGoalAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por DeleteGoalAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<GoalOperationResult> DeleteGoalAsync(
        int goalId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var goal = await _db.Goals.SingleOrDefaultAsync(g => g.Id == goalId, cancellationToken);
        if (goal is null)
        {
            return GoalOperationResult.NotFound();
        }

        var permissions = await _authService.GetPermissionsForGoalAsync(
            goal.OwnerId,
            goal.SharedJourneyId,
            userId,
            cancellationToken,
            goalId);

        if (!permissions.CanDelete)
        {
            return GoalOperationResult.Forbidden();
        }

        var hasMilestones = await _db.Milestones.AnyAsync(m => m.GoalId == goalId, cancellationToken);
        var hasJournalEntries = await _db.JournalEntries.AnyAsync(j => j.GoalId == goalId, cancellationToken);
        var hasTimeCapsules = await _db.TimeCapsules.AnyAsync(c => c.GoalId == goalId, cancellationToken);

        if (hasMilestones || hasJournalEntries || hasTimeCapsules)
        {
            return GoalOperationResult.Conflict(
                "No es seguro eliminar este objetivo porque tiene hitos, entradas de diario o cápsulas asociadas. Puedes pausarlo para retirarlo de tu vista activa.");
        }

        try
        {
            _db.Goals.Remove(goal);
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            _logger.LogInformation("Objetivo {GoalId} eliminado por usuario {UserId}.", goalId, userId);
            return GoalOperationResult.Ok(goalId);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return GoalOperationResult.NotFound();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pgEx &&
            (pgEx.SqlState == PostgresErrorCodes.RestrictViolation || pgEx.SqlState == PostgresErrorCodes.ForeignKeyViolation))
        {
            await transaction.RollbackAsync(cancellationToken);
            return GoalOperationResult.Conflict(
                "No fue posible eliminar el objetivo porque existen registros dependientes en la base de datos.");
        }
    }

    private async Task CreateSelectedInvitationsAsync(
        Goal goal,
        Guid inviterUserId,
        IReadOnlyList<Guid>? invitedUserIds,
        GoalParticipantRole role,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var ids = invitedUserIds?
            .Where(id => id != Guid.Empty && id != inviterUserId)
            .Distinct()
            .Take(20)
            .ToList() ?? [];
        if (ids.Count == 0)
        {
            return;
        }

        var existingIds = await _db.Users
            .Where(u => ids.Contains(u.Id))
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        foreach (var userId in ids.Where(existingIds.Contains))
        {
            await _db.GoalInvitations.AddAsync(new GoalInvitation
            {
                Id = Guid.NewGuid(),
                GoalId = goal.Id,
                InvitedByUserId = inviterUserId,
                InvitedUserId = userId,
                Role = role is GoalParticipantRole.Editor
                    ? GoalParticipantRole.Editor
                    : GoalParticipantRole.Reader,
                Status = GoalInvitationStatus.Pending,
                CreatedAt = now,
                ExpiresAt = now.AddDays(7)
            }, cancellationToken);
        }
    }

    private static bool IsTransitionAllowed(GoalStatus current, GoalStatus target)
    {
        if (current == target)
        {
            return true;
        }

        return (current, target) switch
        {
            (GoalStatus.Active, GoalStatus.Paused) => true,
            (GoalStatus.Active, GoalStatus.Completed) => true,
            (GoalStatus.Paused, GoalStatus.Active) => true,
            (GoalStatus.Completed, GoalStatus.Active) => true,
            _ => false
        };
    }

    private static string FormatStatus(GoalStatus status) => status switch
    {
        GoalStatus.Active => "Activo",
        GoalStatus.Paused => "Pausado",
        GoalStatus.Completed => "Completado",
        _ => status.ToString()
    };

    private static string? NormalizeDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        return description.Trim();
    }

    private static string? BuildSummary(string? description, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        var trimmed = description.Trim();
        return trimmed.Length <= maxLength
            ? trimmed
            : string.Concat(trimmed.AsSpan(0, maxLength - 1), "…");
    }

    private static string EscapeLikePattern(string input)
    {
        return input
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
    }
}
