using HabitTracker.Domain.Common;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Scheduling;
using HabitTracker.Tests.Support;
using Xunit;

namespace HabitTracker.Tests.Domain;

/// <summary>Сценарії SCH-1…SCH-7.</summary>
public class ScheduleTests
{
    [Theory] // SCH-1
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(8)]
    [InlineData(15)]
    public void DailySchedule_IsScheduledOn_AnyDate_ReturnsTrue(int day)
    {
        var schedule = new DailySchedule();

        Assert.True(schedule.IsScheduledOn(TestData.Nov(day)));
    }

    [Theory] // SCH-2
    [InlineData(2, true)]
    [InlineData(3, false)]
    [InlineData(6, true)]
    [InlineData(8, false)]
    public void SelectedDays_IsScheduledOn_MonWedFri_MatchesDayOfWeek(int day, bool expected)
    {
        HabitSchedule schedule = TestData.MonWedFri();

        Assert.Equal(expected, schedule.IsScheduledOn(TestData.Nov(day)));
    }

    [Fact] // SCH-3
    public void SelectedDays_EmptySet_ThrowsValidationException()
    {
        Assert.Throws<ValidationException>(() => new SelectedDaysSchedule(Array.Empty<DayOfWeek>()));
    }

    [Fact]
    public void SelectedDays_InvalidDayValue_ThrowsValidationException()
    {
        Assert.Throws<ValidationException>(() => new SelectedDaysSchedule(new[] { (DayOfWeek)42 }));
    }

    [Fact] // SCH-4
    public void SelectedDays_DuplicateDays_AreMerged()
    {
        var schedule = new SelectedDaysSchedule(
            new[] { DayOfWeek.Monday, DayOfWeek.Monday, DayOfWeek.Friday });

        Assert.Equal(2, schedule.Days.Count);
    }

    [Fact] // SCH-5
    public void SelectedDays_Description_ListsDaysFromMonday()
    {
        var first = new SelectedDaysSchedule(new[] { DayOfWeek.Friday, DayOfWeek.Monday, DayOfWeek.Wednesday });
        var second = new SelectedDaysSchedule(new[] { DayOfWeek.Sunday, DayOfWeek.Monday });

        Assert.Equal("Пн, Ср, Пт", first.Description);
        Assert.Equal("Пн, Нд", second.Description);
    }

    [Fact]
    public void DailySchedule_Description_IsDaily()
    {
        Assert.Equal("Щодня", new DailySchedule().Description);
    }

    [Fact] // SCH-6
    public void SelectedDays_SameDaysInDifferentOrder_AreEqual()
    {
        var first = new SelectedDaysSchedule(new[] { DayOfWeek.Monday, DayOfWeek.Friday });
        var second = new SelectedDaysSchedule(new[] { DayOfWeek.Friday, DayOfWeek.Monday });

        Assert.True(first.Equals(second));
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void Schedules_OfDifferentTypesOrDays_AreNotEqual()
    {
        HabitSchedule daily = new DailySchedule();
        HabitSchedule selected = TestData.MonWedFri();

        Assert.False(daily.Equals(selected));
        Assert.False(selected.Equals(new SelectedDaysSchedule(new[] { DayOfWeek.Monday })));
        Assert.True(daily.Equals(new DailySchedule()));
    }

    [Fact] // SCH-7
    public void GetScheduledDates_ReturnsOnlyScheduledDaysOfRange()
    {
        var week = new DateRange(TestData.Nov(2), TestData.Nov(8));

        List<DateOnly> selected = TestData.MonWedFri().GetScheduledDates(week).ToList();
        List<DateOnly> daily = new DailySchedule().GetScheduledDates(week).ToList();

        Assert.Equal(new[] { TestData.Nov(2), TestData.Nov(4), TestData.Nov(6) }, selected);
        Assert.Equal(7, daily.Count);
    }
}
