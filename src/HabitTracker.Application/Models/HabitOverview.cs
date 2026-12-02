using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Enums;

namespace HabitTracker.Application.Models;

/// <summary>Рядок списку «Мої звички»: звичка з обчисленими показниками прогресу.</summary>
/// <param name="Habit">Звичка.</param>
/// <param name="CategoryName">Назва категорії (<c>null</c>, якщо категорію не знайдено).</param>
/// <param name="Streak">Серії виконання.</param>
/// <param name="CompletionRate">Відсоток виконання за всю історію; <c>null</c>, якщо даних немає.</param>
/// <param name="TodayStatus">Статус звички на сьогодні.</param>
public sealed record HabitOverview(
    Habit Habit,
    string? CategoryName,
    HabitStreak Streak,
    double? CompletionRate,
    DayStatus TodayStatus);
