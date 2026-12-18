using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Services.Goals;

namespace TimeCapsule.Tests;

public sealed class GoalProgressCalculatorTests
{
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(-2, 5, 0)]
    [InlineData(0, 4, 0)]
    [InlineData(1, 2, 50)]
    [InlineData(1, 3, 33)]
    [InlineData(2, 3, 67)]
    [InlineData(1, 8, 13)]
    [InlineData(4, 4, 100)]
    [InlineData(6, 4, 100)]
    public void CalculateAutomaticProgress_HandlesMilestonesAndBounds(
        int completedMilestones,
        int totalMilestones,
        int expectedProgress)
    {
        var progress = GoalProgressCalculator.CalculateAutomaticProgress(
            completedMilestones,
            totalMilestones);

        Assert.Equal(expectedProgress, progress);
    }

    [Fact]
    public void RecalculateAutomaticGoalState_WhenNoMilestones_SetsZeroProgressAndKeepsActive()
    {
        var now = new DateTimeOffset(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);
        var goal = new Goal
        {
            ProgressMode = GoalProgressMode.Automatic,
            Status = GoalStatus.Active,
            Progress = 40,
            CompletedAt = now.AddDays(-1)
        };

        GoalProgressCalculator.RecalculateAutomaticGoalState(goal, 0, 0, now);

        Assert.Equal(0, goal.Progress);
        Assert.Equal(GoalStatus.Active, goal.Status);
        Assert.Null(goal.CompletedAt);
        Assert.Equal(now, goal.UpdatedAt);
    }

    [Fact]
    public void RecalculateAutomaticGoalState_WhenAllMilestonesCompleted_CompletesGoalAndPreservesFirstCompletionTimestamp()
    {
        var firstCompletion = new DateTimeOffset(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);
        var laterRecalculation = firstCompletion.AddHours(3);
        var goal = new Goal
        {
            ProgressMode = GoalProgressMode.Automatic,
            Status = GoalStatus.Active,
            Progress = 0
        };

        GoalProgressCalculator.RecalculateAutomaticGoalState(goal, 3, 3, firstCompletion);

        Assert.Equal(100, goal.Progress);
        Assert.Equal(GoalStatus.Completed, goal.Status);
        Assert.Equal(firstCompletion, goal.CompletedAt);
        Assert.Equal(firstCompletion, goal.UpdatedAt);

        GoalProgressCalculator.RecalculateAutomaticGoalState(goal, 3, 3, laterRecalculation);

        Assert.Equal(100, goal.Progress);
        Assert.Equal(GoalStatus.Completed, goal.Status);
        Assert.Equal(firstCompletion, goal.CompletedAt);
        Assert.Equal(laterRecalculation, goal.UpdatedAt);
    }

    [Fact]
    public void RecalculateAutomaticGoalState_WhenCompletedGoalHasPendingMilestone_ReactivatesGoal()
    {
        var now = new DateTimeOffset(2026, 12, 16, 14, 0, 0, TimeSpan.Zero);
        var goal = new Goal
        {
            ProgressMode = GoalProgressMode.Automatic,
            Status = GoalStatus.Completed,
            Progress = 100,
            CompletedAt = now.AddDays(-1)
        };

        GoalProgressCalculator.RecalculateAutomaticGoalState(goal, 1, 2, now);

        Assert.Equal(50, goal.Progress);
        Assert.Equal(GoalStatus.Active, goal.Status);
        Assert.Null(goal.CompletedAt);
        Assert.Equal(now, goal.UpdatedAt);
    }

    [Fact]
    public void RecalculateAutomaticGoalState_WhenPaused_UpdatesProgressWithoutAutoCompleting()
    {
        var now = new DateTimeOffset(2026, 12, 16, 15, 0, 0, TimeSpan.Zero);
        var goal = new Goal
        {
            ProgressMode = GoalProgressMode.Automatic,
            Status = GoalStatus.Paused,
            Progress = 25,
            CompletedAt = now.AddDays(-2)
        };

        GoalProgressCalculator.RecalculateAutomaticGoalState(goal, 2, 2, now);

        Assert.Equal(100, goal.Progress);
        Assert.Equal(GoalStatus.Paused, goal.Status);
        Assert.Null(goal.CompletedAt);
        Assert.Equal(now, goal.UpdatedAt);
    }

    [Fact]
    public void RecalculateAutomaticGoalState_WhenManualMode_LeavesGoalUntouched()
    {
        var originalUpdate = new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);
        var goal = new Goal
        {
            ProgressMode = GoalProgressMode.Manual,
            Status = GoalStatus.Active,
            Progress = 35,
            UpdatedAt = originalUpdate
        };

        GoalProgressCalculator.RecalculateAutomaticGoalState(goal, 2, 2, originalUpdate.AddDays(5));

        Assert.Equal(35, goal.Progress);
        Assert.Equal(GoalStatus.Active, goal.Status);
        Assert.Null(goal.CompletedAt);
        Assert.Equal(originalUpdate, goal.UpdatedAt);
    }

    [Fact]
    public void ReactivateAutomaticGoalState_WhenPausedWithAllMilestonesCompleted_TransitionsToCompleted()
    {
        var now = new DateTimeOffset(2026, 12, 16, 16, 0, 0, TimeSpan.Zero);
        var goal = new Goal
        {
            ProgressMode = GoalProgressMode.Automatic,
            Status = GoalStatus.Paused,
            Progress = 50
        };

        GoalProgressCalculator.ReactivateAutomaticGoalState(goal, 2, 2, now);

        Assert.Equal(100, goal.Progress);
        Assert.Equal(GoalStatus.Completed, goal.Status);
        Assert.Equal(now, goal.CompletedAt);
    }
}
