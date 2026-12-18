using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;

namespace TimeCapsule.Services.Goals;

/// <summary>
/// Centraliza el cálculo de progreso híbrido y las reglas de coherencia entre Goal y Milestone.
/// </summary>
public static class GoalProgressCalculator
{
    public static DateTimeOffset UtcNowMicrosecond()
    {
        var utc = DateTimeOffset.UtcNow;
        var truncatedTicks = utc.UtcTicks - (utc.UtcTicks % 10);
        return new DateTimeOffset(truncatedTicks, TimeSpan.Zero);
    }

    /// <summary>
    /// Calcula el progreso automático a partir de hitos completados y totales.
    /// </summary>
    /// <param name="completedMilestones">Entrada utilizada por CalculateAutomaticProgress.</param>
    /// <param name="totalMilestones">Entrada utilizada por CalculateAutomaticProgress.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static int CalculateAutomaticProgress(int completedMilestones, int totalMilestones)
    {
        if (totalMilestones <= 0 || completedMilestones <= 0)
        {
            return 0;
        }

        if (completedMilestones >= totalMilestones)
        {
            return 100;
        }

        return (int)Math.Round(
            completedMilestones * 100.0 / totalMilestones,
            MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Recalcula progreso, estado y CompletedAt para un objetivo en modo Automatic.
    /// No reactiva objetivos en pausa; reactiva objetivos completados cuando dejan de tener todos sus hitos completados.
    /// </summary>
    public static void RecalculateAutomaticGoalState(
        Goal goal,
        int completedMilestones,
        int totalMilestones,
        DateTimeOffset now)
    {
        if (goal.ProgressMode != GoalProgressMode.Automatic)
        {
            return;
        }

        var calculatedProgress = CalculateAutomaticProgress(completedMilestones, totalMilestones);
        goal.Progress = calculatedProgress;
        goal.UpdatedAt = now;

        var allMilestonesCompleted = totalMilestones > 0 && completedMilestones == totalMilestones;

        if (goal.Status == GoalStatus.Paused)
        {
            goal.CompletedAt = null;
            return;
        }

        if (allMilestonesCompleted)
        {
            goal.Status = GoalStatus.Completed;
            goal.CompletedAt ??= now;
        }
        else
        {
            goal.Status = GoalStatus.Active;
            goal.CompletedAt = null;
        }
    }

    /// <summary>
    /// Reactiva el estado automático cuando corresponde según la regla definida.
    /// </summary>
    /// <param name="goal">Entrada utilizada por ReactivateAutomaticGoalState.</param>
    /// <param name="completedMilestones">Entrada utilizada por ReactivateAutomaticGoalState.</param>
    /// <param name="totalMilestones">Entrada utilizada por ReactivateAutomaticGoalState.</param>
    /// <param name="now">Entrada utilizada por ReactivateAutomaticGoalState.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static void ReactivateAutomaticGoalState(
        Goal goal,
        int completedMilestones,
        int totalMilestones,
        DateTimeOffset now)
    {
        if (goal.ProgressMode != GoalProgressMode.Automatic)
        {
            return;
        }

        goal.Status = GoalStatus.Active;
        goal.CompletedAt = null;
        RecalculateAutomaticGoalState(goal, completedMilestones, totalMilestones, now);
    }
}
