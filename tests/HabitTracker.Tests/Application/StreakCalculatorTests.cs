using HabitTracker.Application.Models;
using HabitTracker.Application.Services;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Scheduling;
using HabitTracker.Tests.Support;
using static HabitTracker.Tests.Support.TestData;

namespace HabitTracker.Tests.Application;

/// <summary>Тести алгоритму серій.</summary>
public class StreakCalculatorTests
{
    private readonly StreakCalculator _calculator = new();

    private static HashSet<DateOnly> Done(params int[] days) => new(days.Select(Nov));

    private HabitStreak Calc(Habit habit, HashSet<DateOnly> done, DateOnly? today = null) =>
        _calculator.Calculate(habit, done, today ?? Nov(8));

    [Fact]
    public void Daily_AllDaysDoneTodayPending_TodayIsNotCountedAndNotBreaking()
    {
        Habit habit = NewHabit(new DailySchedule(), Nov(2));
        HabitStreak streak = Calc(habit, Done(2, 3, 4, 5, 6, 7));

        Assert.Equal(6, streak.Current);
        Assert.Equal(6, streak.Longest);
        Assert.Equal(Nov(2), streak.LongestStart);
        Assert.Equal(Nov(7), streak.LongestEnd);
    }

    [Fact]
    public void Daily_TodayDone_IsCounted()
    {
        Habit habit = NewHabit(new DailySchedule(), Nov(2));
        Assert.Equal(7, Calc(habit, Done(2, 3, 4, 5, 6, 7, 8)).Current);
    }

    [Fact]
    public void Daily_MissInTheMiddle_ResetsCurrentButKeepsLongest()
    {
        Habit habit = NewHabit(new DailySchedule(), Nov(2));
        HabitStreak streak = Calc(habit, Done(2, 3, 4, 6, 7));

        Assert.Equal(2, streak.Current);
        Assert.Equal(3, streak.Longest);
        Assert.Equal(Nov(2), streak.LongestStart);
        Assert.Equal(Nov(4), streak.LongestEnd);
    }

    [Fact]
    public void Daily_MissYesterday_CurrentIsZero()
    {
        Habit habit = NewHabit(new DailySchedule(), Nov(2));
        HabitStreak streak = Calc(habit, Done(2, 3, 4, 5, 6));

        Assert.Equal(0, streak.Current);
        Assert.Equal(5, streak.Longest);
    }

    [Fact]
    public void Tie_EarliestRunIsReported()
    {
        Habit habit = NewHabit(new DailySchedule(), Nov(2));
        HabitStreak streak = Calc(habit, Done(2, 3, 5, 6));

        Assert.Equal(2, streak.Longest);
        Assert.Equal(Nov(2), streak.LongestStart);
        Assert.Equal(Nov(3), streak.LongestEnd);
    }

    [Fact]
    public void SelectedDays_UnscheduledDaysAreSkipped()
    {
        Habit habit = NewHabit(MonWedFri(), Nov(2));
        HabitStreak streak = Calc(habit, Done(2, 4, 6));

        Assert.Equal(3, streak.Current);
        Assert.Equal(3, streak.Longest);
    }

    [Fact]
    public void SelectedDays_MissedScheduledDay_Resets()
    {
        Habit habit = NewHabit(MonWedFri(), Nov(2));
        HabitStreak streak = Calc(habit, Done(2, 6));

        Assert.Equal(1, streak.Current);
        Assert.Equal(1, streak.Longest);
        Assert.Equal(Nov(2), streak.LongestStart);
    }

    [Fact]
    public void NoRecords_IsZero()
    {
        Habit habit = NewHabit(new DailySchedule(), Nov(2));
        HabitStreak streak = Calc(habit, Done());

        Assert.Equal(0, streak.Current);
        Assert.Equal(0, streak.Longest);
        Assert.Null(streak.LongestStart);
        Assert.Null(streak.LongestEnd);
    }

    [Fact]
    public void StartInFuture_IsNone()
    {
        Habit habit = NewHabit(new DailySchedule(), Nov(10));
        HabitStreak streak = Calc(habit, Done());

        Assert.Equal(0, streak.Current);
        Assert.Equal(0, streak.Longest);
    }

    [Fact]
    public void StartToday_NotDoneYet_IsZero()
    {
        Habit habit = NewHabit(new DailySchedule(), Nov(8));
        Assert.Equal(0, Calc(habit, Done()).Current);
    }

    [Fact]
    public void ScheduleChangedToDaily_PreviouslyUnscheduledDaysNowCountAsMisses()
    {
        // Записи з розкладу Пн/Ср/Пт, але звичка тепер щоденна (зміна розкладу діє на всю історію).
        Habit habit = NewHabit(new DailySchedule(), Nov(2));
        HabitStreak streak = Calc(habit, Done(2, 4, 6));

        Assert.Equal(0, streak.Current);
        Assert.Equal(1, streak.Longest);
        Assert.Equal(Nov(2), streak.LongestStart);
    }

    [Fact]
    public void YearBoundary_StreakContinues()
    {
        Habit habit = NewHabit(new DailySchedule(), new DateOnly(2026, 12, 30));
        var done = new HashSet<DateOnly>
        {
            new(2026, 12, 30), new(2026, 12, 31), new(2027, 1, 1)
        };

        HabitStreak streak = Calc(habit, done, new DateOnly(2027, 1, 2));
        Assert.Equal(3, streak.Current);
    }

    [Fact]
    public void DaylightSavingChange_DoesNotAffectDateArithmetic()
    {
        // 25.10.2026 — перехід на зимовий час у Європі; алгоритм працює з DateOnly, а не з годинами.
        Habit habit = NewHabit(new DailySchedule(), new DateOnly(2026, 10, 24));
        var done = Enumerable.Range(24, 5).Select(day => new DateOnly(2026, 10, day)).ToHashSet();

        Assert.Equal(5, Calc(habit, done, new DateOnly(2026, 10, 29)).Current);
    }
}
