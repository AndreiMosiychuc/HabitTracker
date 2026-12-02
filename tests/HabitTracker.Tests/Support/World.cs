using HabitTracker.Application.Services;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Enums;
using HabitTracker.Domain.Scheduling;

namespace HabitTracker.Tests.Support;

/// <summary>
/// Готове «середовище» для тестів сервісів: тестовий годинник, три in-memory сховища й одна категорія «Спорт».
/// Методи <c>Add…</c> заповнюють дані напряму, обминаючи сервіси, щоб тест перевіряв лише потрібний сервіс.
/// </summary>
internal sealed class World
{
    private int _created;

    public World(DateOnly today)
    {
        Time = new TestTimeProvider(today);
        Sport = new Category("Спорт");
        CategoryRepo.Seed(Sport);
    }

    public TestTimeProvider Time { get; }

    public InMemoryHabitRepository HabitRepo { get; } = new();

    public InMemoryCategoryRepository CategoryRepo { get; } = new();

    public InMemoryRecordRepository RecordRepo { get; } = new();

    public StreakCalculator Streaks { get; } = new();

    public Category Sport { get; }

    public HabitService CreateHabitService() => new(HabitRepo, CategoryRepo, RecordRepo, Time);

    public CategoryService CreateCategoryService() => new(CategoryRepo, HabitRepo);

    public CompletionService CreateCompletionService() => new(HabitRepo, RecordRepo, Time);

    public StatisticsService CreateStatisticsService() => new(HabitRepo, RecordRepo, Streaks, Time);

    public HabitQueryService CreateQueryService() => new(HabitRepo, CategoryRepo, RecordRepo, Streaks, Time);

    /// <summary>Додає категорію.</summary>
    public Category AddCategory(string name)
    {
        var category = new Category(name);
        CategoryRepo.Seed(category);
        return category;
    }

    /// <summary>Додає звичку. Час створення зростає з кожною доданою звичкою, якщо не вказано інший.</summary>
    public Habit AddHabit(
        string name,
        HabitSchedule schedule,
        DateOnly start,
        HabitStatus status = HabitStatus.Active,
        Category? category = null,
        DateTime? createdUtc = null)
    {
        DateTime created = createdUtc ?? new DateTime(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc).AddMinutes(_created++);
        var habit = new Habit(Guid.NewGuid(), name, (category ?? Sport).Id, schedule, start, null, status, created);
        HabitRepo.Seed(habit);
        return habit;
    }

    /// <summary>Додає записи виконання за дати листопада 2026 року.</summary>
    public void CompleteNov(Habit habit, params int[] days) =>
        Complete(habit, days.Select(TestData.Nov).ToArray());

    /// <summary>Додає записи виконання за вказані дати.</summary>
    public void Complete(Habit habit, params DateOnly[] dates)
    {
        foreach (DateOnly date in dates)
        {
            RecordRepo.Seed(new HabitRecord(habit.Id, date, TestData.NowUtc()));
        }
    }
}
