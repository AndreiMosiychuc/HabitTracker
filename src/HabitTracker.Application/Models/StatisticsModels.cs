using HabitTracker.Domain.Common;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Enums;

namespace HabitTracker.Application.Models;

/// <summary>Звичка та її статус на певну дату.</summary>
/// <param name="Habit">Звичка.</param>
/// <param name="Status">Статус на дату.</param>
public sealed record HabitDayStatus(Habit Habit, DayStatus Status);

/// <summary>Підсумок за один день. Відсотки мають тип <c>double?</c>: <c>null</c> означає «немає даних».</summary>
/// <param name="Date">Дата.</param>
/// <param name="Completed">Виконано.</param>
/// <param name="Pending">Очікують (сьогоднішні без відмітки).</param>
/// <param name="Missed">Пропущено.</param>
/// <param name="Items">Заплановані на цей день звички зі статусами.</param>
public sealed record DaySummary(
    DateOnly Date,
    int Completed,
    int Pending,
    int Missed,
    IReadOnlyList<HabitDayStatus> Items)
{
    /// <summary>Кількість запланованих на день звичок, що вже настали (без майбутніх).</summary>
    public int Planned => Completed + Pending + Missed;

    /// <summary>Прогрес дня: виконано з запланованих; <c>null</c>, якщо запланованого немає.</summary>
    public double? ProgressPercent => Planned == 0 ? null : Completed * 100.0 / Planned;
}

/// <summary>Статистика за період. <c>Pending</c> не входить до відсотка.</summary>
/// <param name="Range">Період.</param>
/// <param name="Completed">Виконано.</param>
/// <param name="Missed">Пропущено.</param>
/// <param name="Pending">Очікують.</param>
/// <param name="CompletionRate">Відсоток виконання = виконано / (виконано + пропущено); <c>null</c> без даних.</param>
public sealed record PeriodStatistics(DateRange Range, int Completed, int Missed, int Pending, double? CompletionRate);

/// <summary>Порівняння двох періодів.</summary>
/// <param name="Current">Поточний період.</param>
/// <param name="Previous">Попередній період.</param>
public sealed record PeriodComparison(PeriodStatistics Current, PeriodStatistics Previous)
{
    /// <summary>Різниця відсотків у процентних пунктах; <c>null</c>, якщо один із відсотків невідомий.</summary>
    public double? RateDelta =>
        Current.CompletionRate is { } current && Previous.CompletionRate is { } previous
            ? current - previous
            : null;

    /// <summary>Різниця кількості виконань.</summary>
    public int CompletedDelta => Current.Completed - Previous.Completed;
}

/// <summary>Найкраща серія серед активних звичок.</summary>
/// <param name="HabitId">Звичка.</param>
/// <param name="HabitName">Назва звички.</param>
/// <param name="Length">Довжина серії.</param>
public sealed record BestStreakInfo(Guid HabitId, string HabitName, int Length);

/// <summary>Дані головної панелі.</summary>
/// <param name="ActiveHabitCount">Кількість активних звичок.</param>
/// <param name="Today">Підсумок сьогодні.</param>
/// <param name="Week">Статистика поточного тижня.</param>
/// <param name="Month">Статистика поточного місяця.</param>
/// <param name="BestStreak">Найкраща серія; <c>null</c>, якщо серій ще немає.</param>
public sealed record DashboardSummary(
    int ActiveHabitCount,
    DaySummary Today,
    PeriodStatistics Week,
    PeriodStatistics Month,
    BestStreakInfo? BestStreak);
