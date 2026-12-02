using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Scheduling;

namespace HabitTracker.Tests.Support;

/// <summary>Допоміжні дані для тестів.</summary>
internal static class TestData
{
    /// <summary>Дата в листопаді 2026 року.</summary>
    public static DateOnly Nov(int day) => new(2026, 11, day);

    /// <summary>Розклад «понеділок, середа, п'ятниця» (ПСП).</summary>
    public static HabitSchedule MonWedFri() =>
        new SelectedDaysSchedule(new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday });

    /// <summary>Звичка з розкладом ПСП і початком 2.11 (якщо не вказано інше).</summary>
    public static Habit NewHabit(HabitSchedule? schedule = null, DateOnly? start = null, string name = "Тестова звичка") =>
        new(name, Guid.NewGuid(), schedule ?? MonWedFri(), start ?? Nov(2));

    /// <summary>Фіксований момент у UTC для записів виконання.</summary>
    public static DateTime NowUtc() => new(2026, 11, 9, 8, 0, 0, DateTimeKind.Utc);
}
