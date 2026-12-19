using Microsoft.EntityFrameworkCore;
using TimeCapsule.Data;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.Dashboard;
using TimeCapsule.Services.Time;

namespace TimeCapsule.Services.Dashboard;

/// <summary>
/// Servicio de aplicación que implementa la lógica del dominio representado por DashboardService. Coordina consultas y persistencia mediante las dependencias inyectadas y prepara resultados para los controladores.
/// </summary>
public sealed class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _db;

    /// <summary>
    /// Ejecuta la operación DashboardService con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="db">Entrada utilizada por DashboardService.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public DashboardService(ApplicationDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Ejecuta la operación GetAsync con las entradas indicadas y aplica las reglas de validación y autorización de la implementación.
    /// </summary>
    /// <param name="userId">Entrada utilizada por GetAsync.</param>
    /// <param name="cancellationToken">Entrada utilizada por GetAsync.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<DashboardViewModel> GetAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.DisplayName, u.TimeZoneId })
            .SingleAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var localToday = DateOnly.FromDateTime(
            UserTimeZoneConverter.ToLocal(now, user.TimeZoneId).DateTime);
        var accessibleGoals = _db.Goals
            .AsNoTracking()
            .Where(g =>
                (g.SharedJourneyId == null && g.OwnerId == userId) ||
                (g.SharedJourneyId != null &&
                    (g.SharedJourney!.Members.Any(m => m.UserId == userId) ||
                     g.Participants.Any(p => p.UserId == userId))));

        var goalRows = await accessibleGoals
            .Where(g => g.Status == GoalStatus.Active)
            .OrderBy(g => g.TargetDate)
            .ThenBy(g => g.Title)
            .Take(5)
            .Select(g => new
            {
                Goal = new DashboardGoalViewModel
                {
                    Id = g.Id,
                    Title = g.Title,
                    Progress = g.Progress,
                    Status = g.Status,
                    SharedJourneyName = g.SharedJourney != null ? g.SharedJourney.Name : null
                },
                JourneyMemberNames = g.SharedJourney == null
                    ? new List<string>()
                    : g.SharedJourney.Members.Select(m => m.User.DisplayName).ToList(),
                GoalParticipantNames = g.Participants.Select(p => p.User.DisplayName).ToList()
            })
            .ToListAsync(cancellationToken);
        var goals = goalRows.Select(row =>
        {
            row.Goal.CollaboratorNames = row.JourneyMemberNames
                .Concat(row.GoalParticipantNames)
                .Distinct()
                .OrderBy(name => name)
                .ToArray();
            return row.Goal;
        }).ToArray();

        var upcomingMilestones = await accessibleGoals
            .Where(g => g.Status == GoalStatus.Active)
            .SelectMany(g => g.Milestones
                .Where(m => m.Status != MilestoneStatus.Completed &&
                    m.DueDate.HasValue &&
                    m.DueDate.Value >= localToday)
                .Select(m => new DashboardMilestoneViewModel
                {
                    Id = m.Id,
                    GoalId = g.Id,
                    Title = m.Title,
                    GoalTitle = g.Title,
                    DueDate = m.DueDate!.Value
                }))
            .OrderBy(m => m.DueDate)
            .Take(5)
            .ToListAsync(cancellationToken);

        var journalRows = await _db.JournalEntries
            .AsNoTracking()
            .Where(e => e.UserId == userId ||
                (e.SharedJourneyId.HasValue &&
                    e.SharedJourney!.Members.Any(m => m.UserId == userId)))
            .OrderByDescending(e => e.EntryDate)
            .Take(5)
            .Select(e => new { e.Id, e.Title, e.EntryDate })
            .ToListAsync(cancellationToken);

        var capsuleRows = await _db.TimeCapsules
            .AsNoTracking()
            .Where(c => c.UserId == userId && c.OpenedAt == null)
            .OrderBy(c => c.OpeningDate <= now ? 0 : 1)
            .ThenBy(c => c.OpeningDate)
            .Take(5)
            .Select(c => new
            {
                c.Id,
                c.Title,
                c.OpeningDate,
                c.OpenedAt,
                c.Status
            })
            .ToListAsync(cancellationToken);

        return new DashboardViewModel
        {
            DisplayName = user.DisplayName,
            ActiveGoalCount = await accessibleGoals.CountAsync(
                g => g.Status == GoalStatus.Active,
                cancellationToken),
            UpcomingMilestoneCount = upcomingMilestones.Count,
            Goals = goals,
            UpcomingMilestones = upcomingMilestones,
            RecentEntries = journalRows.Select(e => new DashboardJournalEntryViewModel
            {
                Id = e.Id,
                Title = e.Title,
                EntryDateLocal = UserTimeZoneConverter.ToLocal(e.EntryDate, user.TimeZoneId)
            }).ToArray(),
            Capsules = capsuleRows.Select(c => new DashboardCapsuleViewModel
            {
                Id = c.Id,
                Title = c.Title,
                OpeningDateLocal = UserTimeZoneConverter.ToLocal(c.OpeningDate, user.TimeZoneId),
                Status = c.OpenedAt.HasValue
                    ? TimeCapsuleStatus.Opened
                    : c.OpeningDate <= now
                        ? TimeCapsuleStatus.Available
                        : TimeCapsuleStatus.Sealed
            }).ToArray()
        };
    }
}
