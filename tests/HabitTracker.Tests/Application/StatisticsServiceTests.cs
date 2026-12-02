using HabitTracker.Domain.Common;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Enums;
using HabitTracker.Domain.Scheduling;
using HabitTracker.Tests.Support;
using static HabitTracker.Tests.Support.TestData;

namespace HabitTracker.Tests.Application;

/// <summary>
/// Тести статистики (STA-*). Сценарій S1:
/// A — щоденна, старт 02.11, виконано 2,3,4,6,7 (5 — пропуск, 8 — очікує);
/// B — Пн/Ср/Пт, старт 02.11, виконано 2,4 (6 — пропуск).
/// </summary>
public class StatisticsServiceTests
{
    private readonly World _world = new(Nov(8));
    private readonly Habit _a;
    private readonly Habit _b;

    public StatisticsServiceTests()
    {
        _a = _world.AddHabit("A", new DailySchedule(), Nov(2));
        _b = _world.AddHabit("B", MonWedFri(), Nov(2));
        _world.CompleteNov(_a, 2, 3, 4, 6, 7);
        _world.CompleteNov(_b, 2, 4);
    }

    [Fact]
    public void DaySummary_Today_UnscheduledHabitIsNotPlanned_PendingIsNotMiss()
    {
        var summary = _world.CreateStatisticsService().GetDaySummary(Nov(8));

        Assert.Equal(0, summary.Completed);
        Assert.Equal(1, summary.Pending);
        Assert.Equal(0, summary.Missed);
        Assert.Equal(1, summary.Planned);
        Assert.Equal(0.0, summary.ProgressPercent);
    }

    [Fact]
    public void DaySummary_PastDay_CountsCompletedAndMissed()
    {
        var summary = _world.CreateStatisticsService().GetDaySummary(Nov(6));

        Assert.Equal(1, summary.Completed);
        Assert.Equal(1, summary.Missed);
        Assert.Equal(50.0, summary.ProgressPercent);
    }

    [Fact]
    public void DaySummary_DayWithoutPlans_ProgressIsNull()
    {
        // 01.11 — до старту обох звичок.
        var summary = _world.CreateStatisticsService().GetDaySummary(Nov(1));

        Assert.Equal(0, summary.Planned);
        Assert.Null(summary.ProgressPercent);
    }

    [Fact]
    public void Period_AggregatesAllActiveHabits_PendingExcludedFromRate()
    {
        var stats = _world.CreateStatisticsService().GetPeriodStatistics(new DateRange(Nov(2), Nov(8)));

        Assert.Equal(7, stats.Completed);
        Assert.Equal(2, stats.Missed);
        Assert.Equal(1, stats.Pending);
        Assert.NotNull(stats.CompletionRate);
        Assert.Equal(7 * 100.0 / 9, stats.CompletionRate.Value, 2);
    }

    [Fact]
    public void Period_ArchivedHabitsAreExcluded()
    {
        _world.AddHabit("Архівна", new DailySchedule(), Nov(2), HabitStatus.Archived);

        var stats = _world.CreateStatisticsService().GetPeriodStatistics(new DateRange(Nov(2), Nov(8)));

        Assert.Equal(7, stats.Completed);
        Assert.Equal(2, stats.Missed);
    }

    [Fact]
    public void Period_BeforeAnyStart_RateIsNull()
    {
        var stats = _world.CreateStatisticsService().GetPeriodStatistics(new DateRange(Nov(1), Nov(1)));

        Assert.Equal(0, stats.Completed);
        Assert.Equal(0, stats.Missed);
        Assert.Null(stats.CompletionRate);
    }

    [Fact]
    public void HabitStatistics_SingleHabit()
    {
        var stats = _world.CreateStatisticsService().GetHabitStatistics(_a.Id, new DateRange(Nov(2), Nov(8)));

        Assert.Equal(5, stats.Completed);
        Assert.Equal(1, stats.Missed);
        Assert.Equal(1, stats.Pending);
        Assert.NotNull(stats.CompletionRate);
        Assert.Equal(5 * 100.0 / 6, stats.CompletionRate.Value, 2);
    }

    [Fact]
    public void Streak_ForHabitA()
    {
        var streak = _world.CreateStatisticsService().GetStreak(_a.Id);

        Assert.Equal(2, streak.Current);
        Assert.Equal(3, streak.Longest);
        Assert.Equal(Nov(2), streak.LongestStart);
        Assert.Equal(Nov(4), streak.LongestEnd);
    }

    [Fact]
    public void Compare_PreviousPeriodWithoutData_DeltaIsNull()
    {
        var comparison = _world.CreateStatisticsService().Compare(
            new DateRange(Nov(2), Nov(8)), new DateRange(Nov(1) .AddDays(-6), Nov(1)));

        Assert.Null(comparison.Previous.CompletionRate);
        Assert.Null(comparison.RateDelta);
        Assert.Equal(7, comparison.CompletedDelta);
    }

    [Fact]
    public void Dashboard_CombinesTodayWeekAndMonth()
    {
        _world.AddHabit("Архівна", new DailySchedule(), Nov(2), HabitStatus.Archived);

        var dashboard = _world.CreateStatisticsService().GetDashboard();

        Assert.Equal(2, dashboard.ActiveHabitCount);
        Assert.Equal(1, dashboard.Today.Pending);
        Assert.Equal(7, dashboard.Week.Completed);
        Assert.Equal(7, dashboard.Month.Completed);
    }

    [Fact]
    public void Dashboard_NoHabits_IsEmptyAndSafe()
    {
        var empty = new World(Nov(8));
        var dashboard = empty.CreateStatisticsService().GetDashboard();

        Assert.Equal(0, dashboard.ActiveHabitCount);
        Assert.Null(dashboard.Week.CompletionRate);
        Assert.Null(dashboard.BestStreak);
    }
}
