using HabitTracker.Domain.Common;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Tests.Support;
using Xunit;

namespace HabitTracker.Tests.Domain;

/// <summary>Сценарії RNG-1…RNG-8.</summary>
public class DateRangeTests
{
    [Fact] // RNG-1
    public void Constructor_StartAfterEnd_ThrowsValidationException()
    {
        Assert.Throws<ValidationException>(() => new DateRange(TestData.Nov(8), TestData.Nov(2)));
    }

    [Theory] // RNG-2
    [InlineData(8, 2, 8)]
    [InlineData(4, 2, 8)]
    [InlineData(9, 9, 15)]
    public void ForWeek_ReturnsMondayToSunday(int anyDay, int expectedStart, int expectedEnd)
    {
        DateRange week = DateRange.ForWeek(TestData.Nov(anyDay));

        Assert.Equal(TestData.Nov(expectedStart), week.Start);
        Assert.Equal(TestData.Nov(expectedEnd), week.End);
    }

    [Fact] // RNG-3
    public void ForWeek_AcrossYearBoundary_ReturnsCorrectRange()
    {
        DateRange week = DateRange.ForWeek(new DateOnly(2027, 1, 1));

        Assert.Equal(new DateOnly(2026, 12, 28), week.Start);
        Assert.Equal(new DateOnly(2027, 1, 3), week.End);
    }

    [Fact] // RNG-4
    public void ForMonth_ReturnsFirstToLastDay()
    {
        DateRange month = DateRange.ForMonth(TestData.Nov(15));

        Assert.Equal(TestData.Nov(1), month.Start);
        Assert.Equal(TestData.Nov(30), month.End);
    }

    [Theory] // RNG-5
    [InlineData(2028, 29)]
    [InlineData(2026, 28)]
    public void ForMonth_February_RespectsLeapYear(int year, int expectedLastDay)
    {
        DateRange month = DateRange.ForMonth(new DateOnly(year, 2, 10));

        Assert.Equal(new DateOnly(year, 2, 1), month.Start);
        Assert.Equal(new DateOnly(year, 2, expectedLastDay), month.End);
    }

    [Fact] // RNG-6
    public void DayCount_IncludesBothEnds()
    {
        Assert.Equal(7, new DateRange(TestData.Nov(2), TestData.Nov(8)).DayCount);
        Assert.Equal(1, new DateRange(TestData.Nov(5), TestData.Nov(5)).DayCount);
    }

    [Fact]
    public void Days_EnumeratesEveryDay()
    {
        List<DateOnly> days = new DateRange(TestData.Nov(2), TestData.Nov(4)).Days.ToList();

        Assert.Equal(new[] { TestData.Nov(2), TestData.Nov(3), TestData.Nov(4) }, days);
    }

    [Fact] // RNG-7
    public void Contains_IsInclusiveOnBothEnds()
    {
        var range = new DateRange(TestData.Nov(2), TestData.Nov(8));

        Assert.True(range.Contains(TestData.Nov(2)));
        Assert.True(range.Contains(TestData.Nov(8)));
        Assert.False(range.Contains(TestData.Nov(1)));
        Assert.False(range.Contains(TestData.Nov(9)));
    }

    [Fact] // RNG-8
    public void Intersect_OverlappingRanges_ReturnsCommonPart()
    {
        var first = new DateRange(TestData.Nov(2), TestData.Nov(8));
        var second = new DateRange(TestData.Nov(5), TestData.Nov(12));

        DateRange? result = first.Intersect(second);

        Assert.NotNull(result);
        Assert.Equal(TestData.Nov(5), result.Value.Start);
        Assert.Equal(TestData.Nov(8), result.Value.End);
    }

    [Fact]
    public void Intersect_DisjointRanges_ReturnsNull()
    {
        var first = new DateRange(TestData.Nov(2), TestData.Nov(4));
        var second = new DateRange(TestData.Nov(6), TestData.Nov(8));

        Assert.Null(first.Intersect(second));
    }
}
