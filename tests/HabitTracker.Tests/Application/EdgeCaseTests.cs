using HabitTracker.Application.Models;
using HabitTracker.Domain.Common;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Enums;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Scheduling;
using HabitTracker.Tests.Support;
using static HabitTracker.Tests.Support.TestData;

namespace HabitTracker.Tests.Application;

/// <summary>Граничні випадки: порожні дані, невідомі ідентифікатори, некоректні значення, зміна розкладу.</summary>
public class EdgeCaseTests
{
    private readonly World _world = new(Nov(8));

    [Fact]
    public void EmptyWorld_DaySummaryAndPeriodAreEmptyAndSafe()
    {
        var statistics = _world.CreateStatisticsService();

        var day = statistics.GetDaySummary(Nov(8));
        var period = statistics.GetPeriodStatistics(new DateRange(Nov(2), Nov(8)));

        Assert.Equal(0, day.Planned);
        Assert.Null(day.ProgressPercent);
        Assert.Empty(day.Items);
        Assert.Null(period.CompletionRate);
    }

    [Fact]
    public void EmptyWorld_QueryReturnsEmptyList()
    {
        Assert.Empty(_world.CreateQueryService().Search(new HabitQuery()));
    }

    [Fact]
    public void Query_UnknownSortField_ThrowsValidation()
    {
        var query = new HabitQuery(SortBy: (HabitSortField)99);
        Assert.Throws<ValidationException>(() => _world.CreateQueryService().Search(query));
    }

    [Fact]
    public void Statistics_UnknownHabit_ThrowsNotFound()
    {
        var statistics = _world.CreateStatisticsService();

        Assert.Throws<NotFoundException>(() => statistics.GetStreak(Guid.NewGuid()));
        Assert.Throws<NotFoundException>(
            () => statistics.GetHabitStatistics(Guid.NewGuid(), new DateRange(Nov(2), Nov(8))));
    }

    [Fact]
    public async Task Update_UnknownHabit_ThrowsNotFound()
    {
        var input = new HabitInput("Біг", null, _world.Sport.Id, new DailySchedule(), Nov(2));
        await Assert.ThrowsAsync<NotFoundException>(() => _world.CreateHabitService().UpdateAsync(Guid.NewGuid(), input));
    }

    [Fact]
    public async Task Create_TooLongName_ThrowsValidation()
    {
        var input = new HabitInput(new string('x', Habit.MaxNameLength + 1), null, _world.Sport.Id, new DailySchedule(), Nov(2));
        await Assert.ThrowsAsync<ValidationException>(() => _world.CreateHabitService().CreateAsync(input));
    }

    [Fact]
    public void FutureStart_HabitHasNoStreakAndNoPlannedDaysToday()
    {
        Habit habit = _world.AddHabit("Майбутня", new DailySchedule(), Nov(10));

        Assert.Equal(0, _world.CreateStatisticsService().GetStreak(habit.Id).Longest);
        Assert.Equal(0, _world.CreateStatisticsService().GetDaySummary(Nov(8)).Planned);
    }

    [Fact]
    public async Task FutureStart_MarkingTodayIsRejected()
    {
        Habit habit = _world.AddHabit("Майбутня", new DailySchedule(), Nov(10));
        await Assert.ThrowsAnyAsync<DomainException>(() => _world.CreateCompletionService().MarkCompletedAsync(habit.Id, Nov(8)));
    }

    [Fact]
    public void FutureDay_ShowsUpcomingButIsNotPlanned()
    {
        _world.AddHabit("Щоденна", new DailySchedule(), Nov(2));

        var summary = _world.CreateStatisticsService().GetDaySummary(Nov(9));

        Assert.Equal(0, summary.Planned);
        Assert.Null(summary.ProgressPercent);
        Assert.Equal(DayStatus.Upcoming, Assert.Single(summary.Items).Status);
    }

    [Fact]
    public void ArchivedHabit_IsNotInDayStatuses()
    {
        _world.AddHabit("Архівна", new DailySchedule(), Nov(2), HabitStatus.Archived);

        Assert.Empty(_world.CreateCompletionService().GetDayStatuses(Nov(8)));
    }

    [Fact]
    public async Task ScheduleChange_AppliesToWholeHistory()
    {
        Habit habit = _world.AddHabit("Біг", new DailySchedule(), Nov(2));
        _world.CompleteNov(habit, 2, 4, 6);
        var statistics = _world.CreateStatisticsService();
        var range = new DateRange(Nov(2), Nov(8));

        var before = statistics.GetHabitStatistics(habit.Id, range);
        Assert.Equal(3, before.Completed);
        Assert.Equal(3, before.Missed);

        var input = new HabitInput("Біг", null, _world.Sport.Id, MonWedFri(), Nov(2));
        await _world.CreateHabitService().UpdateAsync(habit.Id, input);

        var after = statistics.GetHabitStatistics(habit.Id, range);
        Assert.Equal(3, after.Completed);
        Assert.Equal(0, after.Missed);
        Assert.Equal(100.0, after.CompletionRate);
    }

    [Fact]
    public async Task DuplicateNames_AreAllowedForHabits_ButCategoriesMustBeUnique()
    {
        var habitService = _world.CreateHabitService();
        var input = new HabitInput("Біг", null, _world.Sport.Id, new DailySchedule(), Nov(2));

        await habitService.CreateAsync(input);
        await habitService.CreateAsync(input);

        Assert.Equal(2, habitService.GetAll().Count);
        await Assert.ThrowsAsync<ValidationException>(() => _world.CreateCategoryService().CreateAsync("  Спорт  "));
    }
}
