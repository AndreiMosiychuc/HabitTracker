using HabitTracker.Application.Models;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Enums;
using HabitTracker.Domain.Scheduling;
using HabitTracker.Tests.Support;
using static HabitTracker.Tests.Support.TestData;

namespace HabitTracker.Tests.Application;

/// <summary>
/// Тести пошуку, фільтрації та сортування.
/// H1 «Ранкова зарядка» (Спорт, виконано 5,6,7), H2 «Читання» (Навчання, 3–7),
/// H3 «Зарядка для очей» (Здоров'я), H4 «Медитація» (архівна).
/// </summary>
public class HabitQueryServiceTests
{
    private readonly World _world = new(Nov(8));
    private readonly Habit _h1;
    private readonly Habit _h2;
    private readonly Habit _h3;
    private readonly Habit _h4;
    private readonly Category _learning;

    public HabitQueryServiceTests()
    {
        _learning = _world.AddCategory("Навчання");
        Category health = _world.AddCategory("Здоров'я");
        Category growth = _world.AddCategory("Саморозвиток");

        _h1 = _world.AddHabit("Ранкова зарядка", new DailySchedule(), Nov(1), createdUtc: new DateTime(2026, 11, 1, 9, 0, 0, DateTimeKind.Utc));
        _h2 = _world.AddHabit("Читання", new DailySchedule(), Nov(2), category: _learning, createdUtc: new DateTime(2026, 11, 2, 9, 0, 0, DateTimeKind.Utc));
        _h3 = _world.AddHabit("Зарядка для очей", new DailySchedule(), Nov(8), category: health, createdUtc: new DateTime(2026, 11, 3, 9, 0, 0, DateTimeKind.Utc));
        _h4 = _world.AddHabit("Медитація", new DailySchedule(), Nov(2), HabitStatus.Archived, growth, new DateTime(2026, 11, 4, 9, 0, 0, DateTimeKind.Utc));

        _world.CompleteNov(_h1, 5, 6, 7);
        _world.CompleteNov(_h2, 3, 4, 5, 6, 7);
    }

    private IReadOnlyList<string> Names(HabitQuery query) =>
        _world.CreateQueryService().Search(query).Select(o => o.Habit.Name).ToList();

    [Fact]
    public void NoFilters_ReturnsAllSortedByName()
    {
        Assert.Equal(
            new[] { "Зарядка для очей", "Медитація", "Ранкова зарядка", "Читання" },
            Names(new HabitQuery()));
    }

    [Fact]
    public void Search_IsCaseInsensitiveSubstring()
    {
        Assert.Equal(
            new[] { "Зарядка для очей", "Ранкова зарядка" },
            Names(new HabitQuery(SearchText: "ЗАРЯДКА")));
    }

    [Fact]
    public void Search_NoMatches_ReturnsEmptyList()
    {
        Assert.Empty(Names(new HabitQuery(SearchText: "плавання")));
    }

    [Fact]
    public void Filter_ByCategory()
    {
        Assert.Equal(new[] { "Читання" }, Names(new HabitQuery(CategoryId: _learning.Id)));
    }

    [Fact]
    public void Filter_ByStatus_Archived()
    {
        Assert.Equal(new[] { "Медитація" }, Names(new HabitQuery(Status: HabitStatus.Archived)));
    }

    [Fact]
    public void Filters_AreCombinedWithAnd()
    {
        Assert.Empty(Names(new HabitQuery(SearchText: "зарядка", CategoryId: _learning.Id)));
    }

    [Fact]
    public void Sort_ByCreatedAtDescending()
    {
        Assert.Equal(
            new[] { "Медитація", "Зарядка для очей", "Читання", "Ранкова зарядка" },
            Names(new HabitQuery(SortBy: HabitSortField.CreatedAt, Descending: true)));
    }

    [Fact]
    public void Sort_ByCurrentStreakDescending_TieBrokenByName()
    {
        // Читання: 5, Ранкова зарядка: 3, решта: 0 (за назвою).
        Assert.Equal(
            new[] { "Читання", "Ранкова зарядка", "Зарядка для очей", "Медитація" },
            Names(new HabitQuery(SortBy: HabitSortField.CurrentStreak, Descending: true)));
    }

    [Fact]
    public void Sort_ByCompletionRate_NullRateGoesFirstAscending()
    {
        // H3 стартує сьогодні й ще нічого не пропустила: частки немає (null).
        var ordered = _world.CreateQueryService()
            .Search(new HabitQuery(Status: HabitStatus.Active, SortBy: HabitSortField.CompletionRate));

        Assert.Equal("Зарядка для очей", ordered[0].Habit.Name);
        Assert.Null(ordered[0].CompletionRate);
    }

    [Fact]
    public void Overview_ContainsCategoryNameStreakAndTodayStatus()
    {
        var reading = _world.CreateQueryService()
            .Search(new HabitQuery(SearchText: "Читання")).Single();

        Assert.Equal("Навчання", reading.CategoryName);
        Assert.Equal(5, reading.Streak.Current);
        Assert.Equal(DayStatus.Pending, reading.TodayStatus);
    }
}
