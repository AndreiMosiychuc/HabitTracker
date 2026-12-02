using HabitTracker.Application.Models;
using HabitTracker.Domain.Entities;

namespace HabitTracker.Application.Services;

/// <summary>Обчислення серій виконання. Чиста функція: не звертається до сховищ.</summary>
public interface IStreakCalculator
{
    /// <summary>Обчислює поточну й найдовшу серії звички.</summary>
    /// <param name="habit">Звичка.</param>
    /// <param name="completedDates">Дати, за які виконання відмічено.</param>
    /// <param name="today">Поточна дата.</param>
    HabitStreak Calculate(Habit habit, IReadOnlySet<DateOnly> completedDates, DateOnly today);
}
